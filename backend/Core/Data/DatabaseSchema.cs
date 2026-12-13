using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SAloha.Api.Core.Data;

/// <summary>
/// Schema kept by the EF migrations (Core/Data/Migrations), applied at start-up or by a
/// deployment step (O1).
/// </summary>
public static class DatabaseSchema
{
    /// <summary>
    /// Brings the database up to the model. A database created before the migrations by
    /// <c>EnsureCreated</c> has no history: the migrations whose tables already exist are recorded
    /// in it (Initial: problems; ItilModules: incidents and other practices), then the rest is
    /// applied. Without this, Migrate would create existing tables again and fail.
    /// </summary>
    public static void Migrate(AppDbContext db, ILogger logger)
    {
        var history = db.GetService<IHistoryRepository>();
        // History table checked in SQL: with EF Core 10, IHistoryRepository.Exists() answers true
        // even when it is missing. A database without a recorded migration but whose tables exist
        // is a database created by EnsureCreated (which may leave an empty history).
        var exists = TableExists(db, "__EFMigrationsHistory");
        if ((!exists || !history.GetAppliedMigrations().Any()) && TableExists(db, "Problems"))
        {
            var baseline = db.Database.GetMigrations()
                .Where(m => m.EndsWith("_Initial") || (m.EndsWith("_ItilModules") && TableExists(db, "Incidents")))
                .ToList();
            logger.LogWarning("Database created without migrations: recording {Migrations} as already applied.",
                string.Join(", ", baseline));
            if (!exists) db.Database.ExecuteSqlRaw(history.GetCreateScript());
            foreach (var id in baseline)
                db.Database.ExecuteSqlRaw(history.GetInsertScript(new HistoryRow(id, ProductInfo.GetVersion())));
        }
        db.Database.Migrate();
    }

    /// <summary>
    /// O1: preparing the database at start-up, or alone (<c>--migrate</c> option: deployment step,
    /// then stop). <c>Database:MigrateOnStartup</c> (true by default) false: the API does not apply
    /// the migrations and refuses to start if some remain, rather than serve an outdated schema.
    /// Then alignment of the built-in reference data (NIS 2).
    /// </summary>
    public static void Prepare(AppDbContext db, IConfiguration config, ILogger logger, bool migrateOnly)
    {
        if (migrateOnly || config.GetValue("Database:MigrateOnStartup", true)) Migrate(db, logger);
        else if (db.Database.GetPendingMigrations().ToList() is { Count: > 0 } pending)
            throw new InvalidOperationException(
                $"{pending.Count} pending migration(s) (latest: {pending[^1]}) and Database:MigrateOnStartup switched off: " +
                "apply the migrations first (dotnet SAloha.Api.dll --migrate).");
        // NIS-18: freeze the validated assessments before aligning the built-in structure (ADR-0012).
        Modules.ComplianceAssessment.AssessmentReferential.FreezeValidated(db);
        Modules.ComplianceAssessment.ReferentialStore.EnsureStructure(db);
        // ORG-10: on upgrade, the organisation's time zone takes the value of Discovery:TimeZone, otherwise Europe/Paris.
        if (!db.OrganisationSettings.Any())
        {
            db.OrganisationSettings.Add(new Organisation.OrganisationSettings { TimeZone = Organisation.OrganisationClock.InitialZone(config) });
            db.SaveChanges();
        }
    }

    private static bool TableExists(AppDbContext db, string table) =>
        db.Database.SqlQueryRaw<bool>(
            "SELECT to_regclass({0}) IS NOT NULL AS \"Value\"", $"public.\"{table}\"").Single();
}
