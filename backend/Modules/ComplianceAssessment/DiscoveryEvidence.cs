using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Modules.ServiceConfigurationManagement;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// NIS-25 : preuve calculée de la découverte, jointe à une réponse sur une exigence de recensement,
/// de cartographie ou de maintien en condition (objectifs 1 et 5 du ReCyF). Calculée dans le
/// périmètre de l'évaluation, puis figée à sa date : elle ne bouge plus quand l'inventaire change.
/// </summary>
public static class DiscoveryEvidence
{
    /// <summary>Type de la preuve (<see cref="AssessmentEvidence.TargetType"/>) : aucun enregistrement visé.</summary>
    public const string Type = "discovery";

    // Theme names of the built-in structure, and those of the ANSSI structure in French (imported, NIS-26).
    private static readonly string[] Themes =
        ["IS inventory", "Information systems mapping", "Operational and security maintenance",
         "Recensement des SI", "Cartographie des systèmes d'information", "Maintien en condition opérationnelle et de sécurité"];

    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Exigence d'une des thématiques visées (accents, casse et apostrophes ignorés).</summary>
    public static bool Eligible(string theme) => Themes.Any(t => StructureFile.Norm(t) == StructureFile.Norm(theme));

    public record Snapshot(string Reference, string Title, string Content);

    /// <summary>
    /// État de la découverte du périmètre : CI par type, actifs du sas par statut, actifs inconnus
    /// (CFG-42), fins de support dépassées ou proches (CFG-47), dernier scan réussi par type, agents
    /// d'inventaire actifs et silencieux (CFG-62).
    /// </summary>
    public static async Task<Snapshot> ComputeAsync(AppDbContext db, int perimeterId, DateTime now, TimeZoneInfo zone)
    {
        var today = OrganisationClock.TodayIn(zone, now);   // ORG-12 : les fins de support se comparent au jour de l'organisation
        var perimeter = await db.Perimeters.AsNoTracking().Where(p => p.Id == perimeterId).Select(p => p.Name).FirstOrDefaultAsync() ?? "";
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => c.PerimeterId == perimeterId && c.Status != "Retired").ToListAsync();
        var rules = await db.EndOfLifeRules.AsNoTracking().ToListAsync();
        var support = cis.Where(c => ConfigurationItem.HardwareTypes.Contains(c.CiType))
            .Select(c => Obsolescence.Of(c, rules, today).State).ToList();
        var assets = await db.Set<DiscoveredAsset>().AsNoTracking().Where(a => a.PerimeterId == perimeterId).ToListAsync();
        var scans = await db.DiscoveryJobs.AsNoTracking()
            .Where(j => j.PerimeterId == perimeterId && j.LastStatus == DiscoveryJob.Succeeded && j.LastRunAt != null)
            .GroupBy(j => j.ScanType).Select(g => new { ScanType = g.Key, Last = g.Max(j => j.LastRunAt) }).ToListAsync();
        var agents = await db.DiscoveryAgents.AsNoTracking().Where(a => a.PerimeterId == perimeterId && a.RevokedAt == null).ToListAsync();

        int unknown = assets.Count(a => a.Unknown), passed = support.Count(s => s == Obsolescence.Passed), near = support.Count(s => s == Obsolescence.Near);
        var silent = agents.Count(a => now - (a.LastReportAt ?? a.EnrolledAt) > AgentReports.SilentAfter);
        string Date(DateTime d) => d.ToString("dd/MM/yyyy", En);

        var sb = new StringBuilder();
        sb.AppendLine($"State of discovery, perimeter “{perimeter}”, on {Date(now)}");
        sb.AppendLine($"CIs (not retired): {cis.Count}" + (cis.Count == 0 ? "" : " — "
            + string.Join(", ", cis.GroupBy(c => c.CiType).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))));
        sb.AppendLine($"Staging area: {assets.Count(a => a.Status == DiscoveredAsset.Reconciled)} reconciled, "
            + $"{assets.Count(a => a.Status == DiscoveredAsset.ToReconcile)} to reconcile, {assets.Count(a => a.Status == DiscoveredAsset.InConflict)} in conflict, "
            + $"{assets.Count(a => a.Status == DiscoveredAsset.Ignored)} ignored");
        sb.AppendLine($"Unknown assets (no account in the directory, no reconciled CI): {unknown}");
        sb.AppendLine($"Ends of support of hardware assets: {passed} passed, {near} near (less than 6 months), "
            + $"{support.Count(s => s == Obsolescence.Unknown)} not specified, out of {support.Count}");
        sb.AppendLine("Last successful scan: " + (scans.Count == 0 ? "none"
            : string.Join(", ", scans.OrderBy(s => s.ScanType).Select(s => $"{s.ScanType} on {Date(s.Last!.Value)}"))));
        sb.Append($"Inventory agents: {agents.Count - silent} active, {silent} silent for more than 30 days");

        var title = $"State of discovery of {Date(now)}: {unknown} unknown asset(s), {passed + near} with end of support passed or near";
        return new Snapshot($"Discovery of {Date(now)}", title.Length <= 200 ? title : title[..200], sb.ToString());
    }
}
