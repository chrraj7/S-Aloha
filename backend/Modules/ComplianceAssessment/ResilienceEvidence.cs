using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// CAR-19 : preuve calculée de la résilience, jointe à une réponse sur une exigence de cartographie, de continuité et
/// reprise d'activité, ou d'exercices et de tests — comme celle de la découverte (NIS-25). Calculée dans le périmètre de
/// l'évaluation, puis figée à sa date.
/// </summary>
public static class ResilienceEvidence
{
    /// <summary>Type de la preuve (<see cref="AssessmentEvidence.TargetType"/>) : aucun enregistrement visé.</summary>
    public const string Type = "resilience";

    // Theme names of the built-in structure, and those of the ANSSI structure in French (imported, NIS-26).
    private static readonly string[] Themes =
        ["Information systems mapping", "Business continuity and recovery", "Exercises, tests and drills",
         "Cartographie des systèmes d'information", "Continuité et reprise d'activité", "Exercices, tests et entraînements"];

    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Exigence d'une des thématiques visées (accents, casse et apostrophes ignorés).</summary>
    public static bool Eligible(string theme) => Themes.Any(t => StructureFile.Norm(t) == StructureFile.Norm(theme));

    /// <summary>Preuves calculées, sans enregistrement visé : elles se lisent par leur résumé daté.</summary>
    public static bool Computed(string targetType) => targetType is DiscoveryEvidence.Type or Type;

    /// <summary>
    /// État de la résilience du périmètre : services En service du périmètre ou supportés par l'un de ses CI, cartographiés,
    /// avec RTO et RPO cibles, dont la durée estimée tient le RTO ; composants critiques du périmètre à fiche de reconstruction
    /// complète ; tests de restauration de ses CI (à jour, échoués, jamais faits) ; services aux écarts de continuité.
    /// </summary>
    public static async Task<DiscoveryEvidence.Snapshot> ComputeAsync(AppDbContext db, int perimeterId, DateTime now, TimeZoneInfo zone)
    {
        var today = OrganisationClock.TodayIn(zone, now);
        var perimeter = await db.Perimeters.AsNoTracking().Where(p => p.Id == perimeterId).Select(p => p.Name).FirstOrDefaultAsync() ?? "";
        // Le périmètre de l'évaluation seul, en lecture : rien d'un autre périmètre n'est compté comme sien.
        var scope = new PerimeterScope(false, new Dictionary<int, string> { [perimeterId] = "User" });
        var graph = await ImpactGraph.LoadAsync(db);
        var perimeterCis = (await db.ConfigurationItems.AsNoTracking().Where(c => c.PerimeterId == perimeterId && c.Status != "Retired")
            .Select(c => c.Id).ToListAsync()).ToHashSet();

        var services = await db.Services.AsNoTracking().Where(s => s.Status == "In service").OrderBy(s => s.Title).ToListAsync();
        var considered = new List<(ServiceLevelManagement.ItService Service, List<ImpactGraph.Node> Map)>();
        foreach (var s in services)
        {
            var map = await CmdbMap.UpstreamOfServiceAsync(db, s.Id, graph);
            if (s.PerimeterId == perimeterId || map.Any(n => perimeterCis.Contains(n.Id))) considered.Add((s, map));
        }
        int mapped = 0, targets = 0, withinRto = 0, incoherent = 0;
        foreach (var (s, map) in considered)
        {
            if (map.Count > 0) mapped++;
            if (s.RtoHours is not null && s.RpoHours is not null) targets++;
            var plan = await Resilience.PlanAsync(db, scope, s.Id, today);
            if (plan.EstimatedHours is { } est && s.RtoHours is { } rto && plan.Count > 0 && est <= rto) withinRto++;
            if ((await Resilience.CoherenceAsync(db, scope, s.Id, today, plan)).Count > 0) incoherent++;
        }

        var critical = await Resilience.CriticalAsync(db, scope, today);
        // Les CI du périmètre sur la carte d'un service En service, et leurs tests de restauration.
        var onMaps = considered.SelectMany(c => c.Map).Select(n => n.Id).Where(perimeterCis.Contains).ToHashSet();
        var tests = await db.RestorationTests.AsNoTracking().Where(t => onMaps.Contains(t.ConfigurationItemId))
            .Select(t => new { t.ConfigurationItemId, t.TestedOn, t.Result, t.Id }).ToListAsync();
        var latest = tests.GroupBy(t => t.ConfigurationItemId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.TestedOn).ThenByDescending(t => t.Id).First());
        var limit = today.AddMonths(-12);
        var upToDate = onMaps.Count(id => tests.Any(t => t.ConfigurationItemId == id && t.Result == "Successful" && t.TestedOn > limit));
        var failed = latest.Values.Count(t => t.Result == "Failed");
        var never = onMaps.Count(id => !latest.ContainsKey(id));
        string Date(DateTime d) => d.ToString("dd/MM/yyyy", En);

        var sb = new StringBuilder();
        sb.AppendLine($"State of resilience, perimeter “{perimeter}”, on {Date(now)}");
        sb.AppendLine($"Services in service: {considered.Count}, of which {mapped} mapped (at least one CI), "
            + $"{targets} with target RTO and RPO, {withinRto} whose estimated rebuild duration meets the target RTO");
        sb.AppendLine($"Critical components: {critical.Count}, of which {critical.Count(c => c.Complete)} with a complete rebuild sheet");
        sb.AppendLine($"Restoration tests of mapped CIs ({onMaps.Count}): {upToDate} successful within the last 12 months, "
            + $"{failed} whose last one failed, {never} never tested");
        sb.Append($"Services with continuity gaps: {incoherent}");

        var title = $"State of resilience of {Date(now)}: {mapped}/{considered.Count} service(s) mapped, "
            + $"{critical.Count(c => !c.Complete)} critical component(s) with an incomplete sheet";
        return new DiscoveryEvidence.Snapshot($"Resilience of {Date(now)}", title.Length <= 200 ? title : title[..200], sb.ToString());
    }
}
