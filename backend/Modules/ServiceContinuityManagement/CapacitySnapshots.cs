using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// SCM-32 : relevé hebdomadaire de la capacité de reconstruction, une ligne par service En service et par semaine. Il fige
/// le niveau et les mesures du service ce jour-là, et ne se modifie plus : le nom et la référence du service y sont copiés,
/// sans clé étrangère, pour survivre à sa suppression.
/// </summary>
public class ReconstructionCapacitySnapshot
{
    public long Id { get; set; }
    /// <summary>Lundi de la semaine relevée, à l'heure de l'organisation (minuit UTC, comme les autres dates sans heure).</summary>
    public DateTime WeekOf { get; set; }
    public int ServiceId { get; set; }
    [MaxLength(20)] public string ServiceReference { get; set; } = "";
    [MaxLength(200)] public string ServiceTitle { get; set; } = "";
    [MaxLength(20)] public string Criticality { get; set; } = "";
    /// <summary>Périmètre du service.</summary>
    public int PerimeterId { get; set; }
    /// <summary>Périmètres dont l'indice compte ce service : le sien et ceux des CI de sa carte (comme CAR-19).</summary>
    public int[] Perimeters { get; set; } = [];
    public int Level { get; set; }
    public int? RtoHours { get; set; }
    public decimal? EstimatedHours { get; set; }
    /// <summary>Version de la formule de l'indice au moment du relevé (SCM-35).</summary>
    public int FormulaVersion { get; set; } = CapacitySnapshots.FormulaVersion;
    public DateTime TakenAt { get; set; }

    /// <summary>Le service tel qu'il a été relevé, pour recalculer l'indice de sa semaine.</summary>
    public ServiceReadiness AsReadiness() => new(ServiceId, ServiceReference, ServiceTitle, Criticality, PerimeterId, RtoHours, null,
        EstimatedHours, Level, ReconstructionCapacity.LevelNames[Level], []);
}

/// <summary>SCM-32 : prise du relevé hebdomadaire.</summary>
public static class CapacitySnapshots
{
    /// <summary>Version de la formule de SCM-35 : poids 3, 2 et 1, niveaux de 0 à 5.</summary>
    public const int FormulaVersion = 1;

    /// <summary>Le lundi de la semaine d'un jour.</summary>
    public static DateTime WeekOf(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>
    /// Fige la semaine de <paramref name="today"/> (le jour de l'organisation) si elle ne l'est pas encore : une ligne par
    /// service En service. Une semaine déjà relevée ne se relève pas une seconde fois. Rend le nombre de lignes écrites.
    /// </summary>
    public static async Task<int> TakeAsync(AppDbContext db, DateTime today, DateTime now)
    {
        var week = DateTime.SpecifyKind(WeekOf(today), DateTimeKind.Utc);
        if (await db.ReconstructionCapacitySnapshots.AnyAsync(s => s.WeekOf == week)) return 0;

        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service").OrderBy(s => s.Id).ToListAsync();
        // Le relevé porte sur tout : il se lit ensuite par périmètre, selon les droits du lecteur.
        var everything = new PerimeterScope(true, new Dictionary<int, string>());
        var proofs = await ExerciseProofs.LastAsync(db, services.Select(s => s.Id).ToList());
        // Chaque préparation devient aussitôt sa ligne : garder celles de tous les services épuisait la mémoire de l'API.
        db.ReconstructionCapacitySnapshots.AddRange(await Resilience.PreparationAsync(db, everything, services, today, (service, preparation) =>
        {
            var readiness = ReconstructionCapacity.Of(service, preparation, proofs.GetValueOrDefault(service.Id), today);
            return new ReconstructionCapacitySnapshot
            {
                WeekOf = week, ServiceId = service.Id, ServiceReference = service.Reference, ServiceTitle = service.Title,
                Criticality = service.Criticality, PerimeterId = service.PerimeterId,
                Perimeters = preparation.Perimeters.Append(service.PerimeterId).Distinct().Order().ToArray(),
                Level = readiness.Level, RtoHours = service.RtoHours, EstimatedHours = readiness.EstimatedHours, TakenAt = now,
            };
        }));
        try { await db.SaveChangesAsync(); }
        // Une autre instance de l'API a relevé la même semaine entre-temps : l'index unique garde un seul relevé.
        catch (DbUpdateException) { return 0; }
        return services.Count;
    }
}

/// <summary>
/// SCM-32 : relève la capacité de reconstruction chaque semaine. La tâche passe à intervalle régulier
/// (Continuity:SnapshotIntervalMinutes, 60 par défaut ; 0 : jamais) et fige la semaine en cours dès qu'elle ne l'est pas :
/// le lundi, à l'heure de l'organisation (ORG-12), ou au premier passage qui suit si l'API était arrêtée ce jour-là.
/// </summary>
public class CapacitySnapshotWorker(IServiceScopeFactory scopes, IConfiguration config, Core.Administration.Heartbeats heartbeats,
    OrganisationClock clock, ILogger<CapacitySnapshotWorker> logger) : BackgroundService
{
    public const string Task = "capacity-snapshots";
    public const string IntervalKey = "Continuity:SnapshotIntervalMinutes";

    protected override async System.Threading.Tasks.Task ExecuteAsync(CancellationToken ct)
    {
        var minutes = config.GetValue(IntervalKey, 60);
        if (minutes <= 0) return;
        var every = TimeSpan.FromMinutes(minutes);
        while (!ct.IsCancellationRequested)
        {
            await System.Threading.Tasks.Task.Delay(every, ct);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var n = await CapacitySnapshots.TakeAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), clock.Today, clock.UtcNow);
                if (n > 0) logger.LogInformation("Capacité de reconstruction : semaine relevée, {Count} service(s).", n);
                heartbeats.Record(Task, true);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Capacité de reconstruction : relevé en échec.");
                heartbeats.Record(Task, false, ex.Message.Split('\n')[0]);
            }
        }
    }
}
