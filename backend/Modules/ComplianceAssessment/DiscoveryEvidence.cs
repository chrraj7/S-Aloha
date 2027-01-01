using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Modules.ComplianceAssessment;

/// <summary>
/// NIS-25 : preuve calculée de la découverte, jointe à une réponse sur une exigence de recensement,
/// de cartographie ou de maintien en condition (objectifs 1 et 5 du ReCyF). Calculée dans le
/// périmètre de l'évaluation, puis figée à sa date : elle ne bouge plus quand l'inventaire change.
/// </summary>
public static class DiscoveryEvidence
{
    /// <summary>Type de la preuve (<see cref="AssessmentEvidence.TargetType"/>) : aucun enregistrement visé.</summary>
    public const string Type = "discovery";

    private static readonly string[] Themes =
        ["Recensement des SI", "Cartographie des systèmes d'information", "Maintien en condition opérationnelle et de sécurité"];

    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Exigence d'une des thématiques visées (accents, casse et apostrophes ignorés).</summary>
    public static bool Eligible(string theme) => Themes.Any(t => StructureFile.Norm(t) == StructureFile.Norm(theme));

    public record Snapshot(string Reference, string Title, string Content);

    /// <summary>
    /// État de la découverte du périmètre : CI par type, actifs du sas par statut, actifs inconnus
    /// (CFG-42), fins de support dépassées ou proches (CFG-47), dernier scan réussi par type, agents
    /// d'inventaire actifs et silencieux (CFG-62), hors identités en attente d'accord (CFG-59).
    /// </summary>
    public static async Task<Snapshot> ComputeAsync(AppDbContext db, int perimeterId, DateTime now, TimeZoneInfo zone)
    {
        var today = OrganisationClock.TodayIn(zone, now);   // ORG-12 : les fins de support se comparent au jour de l'organisation
        var perimeter = await db.Perimeters.AsNoTracking().Where(p => p.Id == perimeterId).Select(p => p.Name).FirstOrDefaultAsync() ?? "";
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => c.PerimeterId == perimeterId && c.Status != "Retiré").ToListAsync();
        var rules = await db.EndOfLifeRules.AsNoTracking().ToListAsync();
        var support = cis.Where(c => ConfigurationItem.HardwareTypes.Contains(c.CiType))
            .Select(c => Obsolescence.Of(c, rules, today).State).ToList();
        var assets = await db.Set<DiscoveredAsset>().AsNoTracking().Where(a => a.PerimeterId == perimeterId).ToListAsync();
        var scans = await db.DiscoveryJobs.AsNoTracking()
            .Where(j => j.PerimeterId == perimeterId && j.LastStatus == DiscoveryJob.Succeeded && j.LastRunAt != null)
            .GroupBy(j => j.ScanType).Select(g => new { ScanType = g.Key, Last = g.Max(j => j.LastRunAt) }).ToListAsync();
        // CFG-59 : une identité en attente d'accord n'est pas encore un agent du parc (ses rapports attendent).
        var agents = await db.DiscoveryAgents.AsNoTracking()
            .Where(a => a.PerimeterId == perimeterId && a.RevokedAt == null && a.PendingSince == null).ToListAsync();

        int unknown = assets.Count(a => a.Unknown), passed = support.Count(s => s == Obsolescence.Passed), near = support.Count(s => s == Obsolescence.Near);
        var silent = agents.Count(a => now - (a.LastReportAt ?? a.EnrolledAt) > AgentReports.SilentAfter);
        string Date(DateTime d) => d.ToString("dd/MM/yyyy", Fr);

        var sb = new StringBuilder();
        sb.AppendLine($"État de la découverte, périmètre « {perimeter} », le {Date(now)}");
        sb.AppendLine($"CI (hors retirés) : {cis.Count}" + (cis.Count == 0 ? "" : " — "
            + string.Join(", ", cis.GroupBy(c => c.CiType).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))));
        sb.AppendLine($"Sas de staging : {assets.Count(a => a.Status == DiscoveredAsset.Reconciled)} rapproché(s), "
            + $"{assets.Count(a => a.Status == DiscoveredAsset.ToReconcile)} à rapprocher, {assets.Count(a => a.Status == DiscoveredAsset.InConflict)} en conflit, "
            + $"{assets.Count(a => a.Status == DiscoveredAsset.Ignored)} ignoré(s)");
        sb.AppendLine($"Actifs inconnus (ni compte dans l'annuaire, ni CI rapproché) : {unknown}");
        sb.AppendLine($"Fins de support des actifs matériels : {passed} dépassée(s), {near} proche(s) (moins de 6 mois), "
            + $"{support.Count(s => s == Obsolescence.Unknown)} non renseignée(s), sur {support.Count}");
        sb.AppendLine("Dernier scan réussi : " + (scans.Count == 0 ? "aucun"
            : string.Join(", ", scans.OrderBy(s => s.ScanType).Select(s => $"{s.ScanType} le {Date(s.Last!.Value)}"))));
        sb.Append($"Agents d'inventaire : {agents.Count - silent} actif(s), {silent} silencieux depuis plus de 30 jours");

        var title = $"État de la découverte du {Date(now)} : {unknown} actif(s) inconnu(s), {passed + near} en fin de support dépassée ou proche";
        return new Snapshot($"Découverte du {Date(now)}", title.Length <= 200 ? title : title[..200], sb.ToString());
    }
}
