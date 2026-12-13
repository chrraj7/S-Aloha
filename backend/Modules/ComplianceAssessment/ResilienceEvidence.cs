using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Modules.ComplianceAssessment;

/// <summary>
/// CAR-19: computed evidence of resilience, attached to an answer on a mapping, business continuity and recovery, or
/// exercises and tests requirement — like that of discovery (NIS-25). Computed within the assessment's perimeter, then
/// frozen at its date.
/// </summary>
public static class ResilienceEvidence
{
    /// <summary>Type of the evidence (<see cref="AssessmentEvidence.TargetType"/>): no record targeted.</summary>
    public const string Type = "resilience";

    // Theme names of the built-in structure, and those of the ANSSI structure in French (imported, NIS-26).
    private static readonly string[] Themes =
        ["Information systems mapping", "Business continuity and recovery", "Exercises, tests and drills",
         "Cartographie des systèmes d'information", "Continuité et reprise d'activité", "Exercices, tests et entraînements"];

    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Requirement of one of the targeted themes (accents, case and apostrophes ignored).</summary>
    public static bool Eligible(string theme) => Themes.Any(t => StructureFile.Norm(t) == StructureFile.Norm(theme));

    /// <summary>Computed evidence, without a targeted record: it reads through its dated summary.</summary>
    public static bool Computed(string targetType) => targetType is DiscoveryEvidence.Type or Type;

    /// <summary>
    /// State of resilience of the perimeter: In service services of the perimeter or supported by one of its CIs, mapped,
    /// with target RTO and RPO, whose estimated duration meets the RTO; critical components of the perimeter with a complete
    /// rebuild record; restore tests of its CIs (up to date, failed, never done); services with continuity gaps.
    /// </summary>
    public static async Task<DiscoveryEvidence.Snapshot> ComputeAsync(AppDbContext db, int perimeterId, DateTime now, TimeZoneInfo zone)
    {
        var today = OrganisationClock.TodayIn(zone, now);
        var perimeter = await db.Perimeters.AsNoTracking().Where(p => p.Id == perimeterId).Select(p => p.Name).FirstOrDefaultAsync() ?? "";
        // The assessment's perimeter alone, read-only: nothing from another perimeter is counted as its own.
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
        // The CIs of the perimeter on the map of an In service service, and their restore tests.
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
