using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;
using Tafarina.Api.Modules.ServiceContinuityManagement;

namespace Tafarina.Api.Modules.ComplianceAssessment;

/// <summary>
/// CAR-19 : preuve calculée de la résilience, jointe à une réponse sur une exigence de cartographie, de continuité et
/// reprise d'activité, ou d'exercices et de tests — comme celle de la découverte (NIS-25). Calculée dans le périmètre de
/// l'évaluation, puis figée à sa date.
/// </summary>
public static class ResilienceEvidence
{
    /// <summary>Type de la preuve (<see cref="AssessmentEvidence.TargetType"/>) : aucun enregistrement visé.</summary>
    public const string Type = "resilience";

    private static readonly string[] Themes =
        ["Cartographie des systèmes d'information", "Continuité et reprise d'activité", "Exercices, tests et entraînements"];

    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    // Le texte figé se lit comme les pages de la continuité : nombres accordés (0 et 1 au singulier), âge dit en clair.
    private static string N(int n, string one, string many) => $"{n} {(n > 1 ? many : one)}";
    /// <summary>L'âge d'un fait en jours, comme le disent les pages : aujourd'hui, hier, il y a 12 jours.</summary>
    public static string Ago(int days) => days switch { 0 => "aujourd'hui", 1 => "hier", _ => $"il y a {days} jours" };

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
        var perimeterCis = (await db.ConfigurationItems.AsNoTracking().Where(c => c.PerimeterId == perimeterId && c.Status != "Retiré")
            .Select(c => c.Id).ToListAsync()).ToHashSet();

        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service").OrderBy(s => s.Title).ToListAsync();
        // CI retirés et appuis de tous les services lus une fois, plan et écarts sur une seule lecture de la CMDB (#1014 : trois
        // lectures par service).
        var retired = await CmdbMap.RetiredAsync(db);
        var supporting = (await CmdbMap.SupportsAsync(db, services.Select(s => s.Id))).ToLookup(x => x.ServiceId, x => x.CiId);
        var considered = new List<(ServiceLevelManagement.ItService Service, List<ImpactGraph.Node> Map)>();
        foreach (var s in services)
        {
            var map = CmdbMap.UpstreamOfService(supporting[s.Id], retired, graph);
            if (s.PerimeterId == perimeterId || map.Any(n => perimeterCis.Contains(n.Id))) considered.Add((s, map));
        }
        var mapped = considered.Count(c => c.Map.Count > 0);
        var targets = considered.Count(c => c.Service.RtoHours is not null && c.Service.RpoHours is not null);
        var outcomes = await Resilience.ContinuityAsync(db, scope, considered.Select(c => c.Service).ToList(), (s, plan, issues) =>
            (WithinRto: plan.EstimatedHours is { } est && s.RtoHours is { } rto && plan.Count > 0 && est <= rto, Incoherent: issues.Count > 0));
        var withinRto = outcomes.Count(o => o.WithinRto);
        var incoherent = outcomes.Count(o => o.Incoherent);

        var critical = await Resilience.CriticalAsync(db, scope, today);
        // Les CI du périmètre sur la carte d'un service En service, et leurs tests de restauration.
        var onMaps = considered.SelectMany(c => c.Map).Select(n => n.Id).Where(perimeterCis.Contains).ToHashSet();
        var tests = await db.RestorationTests.AsNoTracking().Where(t => onMaps.Contains(t.ConfigurationItemId))
            .Select(t => new { t.ConfigurationItemId, t.TestedOn, t.Result, t.Id }).ToListAsync();
        var latest = tests.GroupBy(t => t.ConfigurationItemId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.TestedOn).ThenByDescending(t => t.Id).First());
        var limit = today.AddMonths(-12);
        var upToDate = onMaps.Count(id => tests.Any(t => t.ConfigurationItemId == id && t.Result == "Réussi" && t.TestedOn > limit));
        var failed = latest.Values.Count(t => t.Result == "Échoué");
        var never = onMaps.Count(id => !latest.ContainsKey(id));
        string Date(DateTime d) => d.ToString("dd/MM/yyyy", Fr);

        var sb = new StringBuilder();
        sb.AppendLine($"État de la résilience, périmètre « {perimeter} », le {Date(now)}");
        sb.AppendLine($"Services en service : {considered.Count}, dont {mapped} {(mapped > 1 ? "cartographiés" : "cartographié")} (au moins un CI), "
            + $"{targets} avec RTO et RPO cibles, {withinRto} dont la durée estimée de reconstruction tient le RTO cible");
        sb.AppendLine($"Composants critiques : {critical.Count}, dont {critical.Count(c => c.Complete)} à fiche de reconstruction complète");
        sb.AppendLine($"Tests de restauration des CI cartographiés ({onMaps.Count}) : {N(upToDate, "réussi", "réussis")} depuis moins de 12 mois, "
            + $"{failed} dont le dernier a échoué, {never} jamais {(never > 1 ? "testés" : "testé")}");
        sb.AppendLine($"Services aux écarts de continuité : {incoherent}");

        // SCM-24 : l'état de la capacité de reconstruction, dans le même périmètre.
        var rows = await ReconstructionCapacity.RowsAsync(db, scope, [perimeterId], today);
        sb.AppendLine($"Indice de capacité de reconstruction : {ReconstructionCapacity.Index(rows)?.ToString(Fr) ?? "sans objet"} sur 100 ; services par niveau : "
            + string.Join(", ", Enumerable.Range(0, 6).Select(l => $"{l} {ReconstructionCapacity.LevelNames[l]} : {rows.Count(r => r.Level == l)}")));
        var exercises = await db.ContinuityExercises.AsNoTracking()
            .Where(x => x.PerimeterId == perimeterId && (x.Status == "Réalisé" || x.Status == "Clos") && x.PerformedOn > limit).Select(x => new { x.Id, x.Type, x.Format }).ToListAsync();
        foreach (var (type, label) in new[] { ("Reprise", "Reprises"), ("Crise", "Crises") })
        {
            var ofType = exercises.Where(x => x.Type == type).ToList();
            var formats = ContinuityExercise.Formats.Select(f => (Format: f, Count: ofType.Count(x => x.Format == f))).Where(x => x.Count > 0).Select(x => $"{x.Format} : {x.Count}");
            sb.AppendLine($"{label} réalisées depuis 12 mois : {ofType.Count}" + (ofType.Count > 0 ? $" ({string.Join(", ", formats)})" : ""));
        }
        var proven = rows.Where(r => r.LastProofOn > limit).ToList();
        sb.AppendLine($"Services éprouvés depuis 12 mois : {proven.Count}, dont {proven.Count(r => r.LastRecoveryHours is { } h && r.RtoHours is { } rto && h <= rto)} "
            + $"dont le temps de reprise mesuré tient le RTO cible ; preuves à confirmer : {rows.Count(r => r.ProofToConfirm)}");
        var indicators = await ContinuityIndicators.ComputeAsync(db, scope, [perimeterId], today, today.AddDays(1), today, zone);
        sb.AppendLine($"Constats d'exercice sans suite : {indicators.OpenFindings} ; suites en retard : {indicators.LateFollowUps}");
        sb.Append($"Taux de préparation : {(indicators.PreparationPercent is { } rate ? $"{rate.ToString("0.#", Fr)} % ({N(indicators.PreparationReady ?? 0, "point prêt et à jour", "points prêts et à jour")} sur {indicators.PreparationTotal})" : "sans objet")} ; "
            + $"dossier de reconstruction hors ligne : {(indicators.OfflineKitAgeDays is { } age ? $"produit {Ago(age)}" : "jamais produit")}");

        var title = $"État de la résilience du {Date(now)} : {mapped}/{considered.Count} {(mapped > 1 ? "services cartographiés" : "service cartographié")}, "
            + $"{N(critical.Count(c => !c.Complete), "composant critique", "composants critiques")} à fiche incomplète";
        return new DiscoveryEvidence.Snapshot($"Résilience du {Date(now)}", title.Length <= 200 ? title : title[..200], sb.ToString());
    }
}
