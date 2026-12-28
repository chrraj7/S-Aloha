using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// SCM-50 : le brouillon d'un scénario d'exercice, valeur de la proposition (JSON) : le scénario, avec sa chronologie
/// d'événements, et les objectifs. Accepté, il remplit ces deux champs de l'exercice par sa modification (SCM-51).
/// </summary>
public record ScenarioDraft(string? Scenario, string? Objectives)
{
    public const int MaxScenario = 8000, MaxObjectives = 2000;
    /// <summary>Le JSON du brouillon : ses deux textes et l'écriture JSON.</summary>
    public const int MaxValue = 11000;

    public static ScenarioDraft? Parse(string? json)
    {
        try { return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<ScenarioDraft>(json, JsonSerializerOptions.Web); }
        catch (JsonException) { return null; }
    }

    public ScenarioDraft Normalized() => new(Scenario?.Trim() ?? "", Objectives?.Trim() ?? "");

    /// <summary>Ce que l'exercice porte : la valeur qu'un brouillon accepté tel quel lui donne.</summary>
    public static ScenarioDraft Of(ContinuityExercise e) => new ScenarioDraft(e.Description, e.Objectives).Normalized();

    public string? Error()
    {
        if (string.IsNullOrWhiteSpace(Scenario)) return "Scénario vide.";
        if (Scenario.Length > MaxScenario) return $"Scénario : {MaxScenario} caractères au plus.";
        if (string.IsNullOrWhiteSpace(Objectives)) return "Objectifs vides.";
        if (Objectives.Length > MaxObjectives) return $"Objectifs : {MaxObjectives} caractères au plus.";
        return null;
    }

    public string Json() => JsonSerializer.Serialize(this, JsonSerializerOptions.Web);

    /// <summary>OPT-14 : contrôle de la valeur déposée par le conteneur.</summary>
    public static Task<string?> ValidateAsync(AppDbContext _, object __, string value) =>
        Task.FromResult(Parse(value) is { } draft ? draft.Normalized().Error() : "Brouillon de scénario illisible : JSON attendu.");
}

/// <summary>Une fiche que le brouillon peut citer : sa référence, et l'enregistrement qu'elle désigne.</summary>
public record DraftCitable(string Reference, string Type, int Id);

/// <summary>
/// Les sources d'un brouillon de la continuité (SCM-50, SCM-51) : le texte envoyé au modèle, dates et heures écrites
/// <c>JJ/MM/AAAA HH:mm</c> dans le fuseau de l'organisation ; les personnes et les composants qu'il nomme, à pseudonymiser
/// (OPT-24) ; les fiches qu'il peut citer.
/// </summary>
public record ExerciseDraftSources(string Text, IReadOnlyList<string> People, IReadOnlyList<string> Hosts, IReadOnlyList<DraftCitable> Records,
    string TimeZone);

/// <summary>Un constat d'un exercice précédent, source d'un scénario.</summary>
public record PreviousFinding(string Reference, DateTime? PerformedOn, string Severity, string Text, string? FollowUp, string? LinkedReference);

/// <summary>
/// SCM-50, SCM-51 : les trois tâches de la rédaction assistée sur un exercice — leur état requis, et leurs sources en
/// fonctions pures. Les sources ne nomment que ce que tout lecteur de l'exercice voit : un CI d'un autre périmètre que
/// celui de l'exercice y reste « CI d'un autre périmètre » (CAR-08), même si le demandeur le voit ; le brouillon accepté
/// sera lu de tous ceux qui voient l'exercice.
/// </summary>
public static class ExerciseDrafts
{
    public const string ScenarioField = "scenario", SituationField = "situationReport", FeedbackField = "feedback";
    /// <summary>Un point de situation tient dans une entrée du journal (SCM-15).</summary>
    public const int MaxSituation = 2000;
    public const int MaxFeedback = 8000;
    /// <summary>Nature de l'entrée du journal qu'un point de situation accepté ajoute.</summary>
    public const string SituationKind = "Point de situation";
    /// <summary>Bornes des sources : texte libre gardé, entrées du journal et constats lus au plus.</summary>
    public const int FieldMax = 2000, LineMax = 300, SituationLog = 10, FeedbackLog = 30, PreviousExercises = 5, PreviousFindings = 20;

    public static readonly string[] Tasks =
        [AssistedDraftingTasks.ExerciseScenario, AssistedDraftingTasks.SituationReport, AssistedDraftingTasks.ExerciseFeedback];

    /// <summary>SCM-50 : l'état que la tâche demande ; le refus à rendre, ou null.</summary>
    public static string? Ineligible(string task, ContinuityExercise e) => task switch
    {
        AssistedDraftingTasks.ExerciseScenario when e.Status != "Planifié" => $"Un scénario se prépare sur un exercice Planifié : celui-ci est « {e.Status} ».",
        AssistedDraftingTasks.ExerciseScenario when e.Format == ContinuityExercise.RealActivation => "Une activation réelle n'a pas de scénario à préparer.",
        AssistedDraftingTasks.SituationReport when e.Status != "En cours" || e.StartedAt is null =>
            $"Un point de situation se prépare sur une opération En cours : l'exercice est « {e.Status} ».",
        AssistedDraftingTasks.ExerciseFeedback when e.Status != "Réalisé" => $"Un retour d'expérience se prépare sur un exercice Réalisé : celui-ci est « {e.Status} ».",
        _ => null,
    };

    /// <summary>La portée de lecture des sources : celle de tout lecteur de l'exercice, son seul périmètre.</summary>
    public static PerimeterScope ReaderScope(int perimeterId) => new(false, new Dictionary<int, string> { [perimeterId] = "User" });

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");
    private static string Hours(decimal h) => h.ToString("0.#", French) + " h";
    private static string Or(string? v) => string.IsNullOrWhiteSpace(v) ? "—" : v.Trim();
    private static string Day(DateTime day) => day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string Cut(string? text, int max)
    {
        var t = (text ?? "").Trim();
        return t.Length <= max ? t : t[..max].TrimEnd() + " […]";
    }

    /// <summary>RED-06 : le format imposé des dates et heures, que le contrôle des faits compare.</summary>
    public static string Stamp(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    private static string Targets(int? rto, int? rpo) =>
        $"RTO cible {(rto is { } r ? $"{r} h" : "non fixé")}, RPO cible {(rpo is { } p ? $"{p} h" : "non fixé")}";

    private static StringBuilder Head(ContinuityExercise e, TimeZoneInfo zone)
    {
        var b = new StringBuilder();
        b.AppendLine($"Exercice {e.Reference} : {e.Title}");
        b.AppendLine($"Type : {e.Type} · Format : {e.Format} · Nature du scénario : {e.ScenarioKind} · Statut : {e.Status}");
        b.AppendLine($"Dates et heures dans le fuseau {zone.Id}, au format JJ/MM/AAAA HH:mm.");
        return b;
    }

    private static void Log(StringBuilder b, IEnumerable<ExerciseLogEntry> log, TimeZoneInfo zone)
    {
        var any = false;
        foreach (var l in log.OrderBy(l => l.At).ThenBy(l => l.Id))
        {
            any = true;
            b.AppendLine($"- {Stamp(l.At, zone)} — [{l.Kind}] {Cut(l.Text, LineMax).Replace("\n", " ")}");
        }
        if (!any) b.AppendLine("(aucune)");
    }

    private static List<DraftCitable> Citable(ContinuityExercise e) =>
        [new(e.Reference, "exercise", e.Id), .. e.Services.Where(s => s.Service is not null).Select(s => new DraftCitable(s.Service!.Reference, "service", s.ServiceId))];

    private static List<string> PeopleOf(ContinuityExercise e, IEnumerable<ExerciseLogEntry>? log = null) =>
        new[] { e.OwnerId, e.OwnerDisplayName, e.CreatedBy, e.CreatedByDisplayName }
            .Concat(e.Participants.Where(p => p.PrincipalType == "User").SelectMany(p => new[] { p.PrincipalId, p.PrincipalDisplayName }))
            .Concat(e.Services.SelectMany(s => new[] { s.RecoveredBy, s.RecoveredByDisplayName }))
            .Concat((log ?? []).SelectMany(l => new[] { l.Author, l.AuthorDisplayName }))
            .Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>
    /// SCM-50, scénario d'exercice : les services visés — criticité, cibles, niveau de préparation et ce qui leur manque —,
    /// leurs cartes et leurs composants critiques, et les constats des exercices précédents.
    /// </summary>
    public static ExerciseDraftSources Scenario(ContinuityExercise e, IReadOnlyList<(ServiceReadiness Readiness, Resilience.Preparation Card)> services,
        IReadOnlyList<PreviousFinding> previous, TimeZoneInfo zone)
    {
        var b = Head(e, zone);
        if (e.PlannedOn is { } planned) b.AppendLine($"Date prévue : {Day(planned)}");
        b.AppendLine($"Participants désignés : {e.Participants.Count}");
        if (!string.IsNullOrWhiteSpace(e.Description)) b.AppendLine("Scénario déjà saisi :").AppendLine(Cut(e.Description, FieldMax));
        if (!string.IsNullOrWhiteSpace(e.Objectives)) b.AppendLine("Objectifs déjà saisis :").AppendLine(Cut(e.Objectives, FieldMax));
        var hosts = new List<string>();
        b.AppendLine().AppendLine("Services visés :");
        if (services.Count == 0) b.AppendLine("(aucun : exercice de crise sans service visé)");
        foreach (var (r, card) in services)
        {
            b.AppendLine($"- {r.Reference} {r.Title} — criticité {r.Criticality}, {Targets(r.RtoHours, r.RpoHours)}, niveau de préparation {r.Level} ({r.LevelName})");
            foreach (var missing in r.Missing) b.AppendLine($"  Il lui manque : {missing}");
            var items = card.Plan.Waves.SelectMany(w => w.Items).ToList();
            b.AppendLine($"  Carte : {card.Count} composants, {card.Plan.Waves.Count} vagues de reconstruction"
                + (card.Plan.EstimatedHours is { } hours ? $", durée estimée {Hours(hours)}" : ", durée estimée inconnue"));
            var critical = items.Where(i => i.Critical).ToList();
            if (critical.Count > 0)
                b.AppendLine($"  Composants critiques : {string.Join(", ", critical.Select(i => i.Hidden ? CmdbMap.Hidden : $"{i.Title} ({i.CiType})").Distinct())}");
            hosts.AddRange(items.Where(i => !i.Hidden).Select(i => i.Title));
        }
        b.AppendLine().AppendLine("Constats des exercices précédents :");
        if (previous.Count == 0) b.AppendLine("(aucun)");
        foreach (var f in previous)
            b.AppendLine($"- {f.Reference}{(f.PerformedOn is { } on ? $", réalisé le {Day(on)}" : "")} — [{f.Severity}] {Cut(f.Text, LineMax)}"
                + (f.FollowUp is null ? " (sans suite)" : $" (suite : {f.FollowUp}{(f.LinkedReference is null ? "" : $" {f.LinkedReference}")})"));
        return new ExerciseDraftSources(b.ToString().TrimEnd(), PeopleOf(e), hosts.Distinct().ToList(), Citable(e), zone.Id);
    }

    /// <summary>
    /// SCM-50, point de situation : l'avancement, les étapes en cours, en retard et en échec, chaque service visé — repris,
    /// ou sa reprise projetée face à son RTO —, et les dernières entrées du journal.
    /// </summary>
    public static ExerciseDraftSources Situation(ContinuityExercise e, IReadOnlyList<ExerciseStep> steps, IReadOnlyList<ExerciseLogEntry> log,
        DateTime now, TimeZoneInfo zone)
    {
        var scope = ReaderScope(e.PerimeterId);
        var table = ExerciseConductTable.Of(e, steps, now, scope);
        var t0 = e.StartedAt ?? now;
        var b = Head(e, zone);
        b.AppendLine($"Départ de l'opération (T0) : {Stamp(t0, zone)}");
        b.AppendLine($"Point établi le : {Stamp(now, zone)} · Temps écoulé depuis T0 : {Hours(Math.Round((decimal)(now - t0).TotalHours, 1))}");
        if (e.Measured)
        {
            b.AppendLine($"Avancement : {table.Done} étapes faites sur {table.Total}");
            foreach (var w in table.Waves) b.AppendLine($"- Vague {w.Wave} : {w.Done} sur {w.Total}");
            void Steps(string title, IReadOnlyList<ExerciseStepView> list, Func<ExerciseStepView, string> more)
            {
                b.AppendLine($"{title} : {list.Count}");
                foreach (var s in list) b.AppendLine($"- {s.Title}{more(s)}");
            }
            var late = table.Late.Select(s => s.Id).ToHashSet();
            Steps("Étapes en cours", table.Running, s => (s.StartedAt is { } at ? $", lancée le {Stamp(at, zone)}" : "")
                + (s.PlannedHours is { } p ? $", durée prévue {Hours(p)}" : "") + (late.Contains(s.Id) ? ", en retard" : "")
                + (s.AssigneeDisplayName is { Length: > 0 } who ? $", par {who}" : ""));
            Steps("Étapes en échec", table.Failed, s => s.EndedAt is { } at ? $", en échec le {Stamp(at, zone)}" : "");
            b.AppendLine($"Étapes prêtes à lancer : {table.Ready.Count}");
            b.AppendLine().AppendLine("Services visés :");
            foreach (var s in table.Services)
            {
                var line = $"- {s.Reference} {s.Title} — criticité {s.Criticality}, " + (s.RtoHours is { } rto
                    ? $"RTO cible {rto} h, soit une reprise attendue au plus tard le {Stamp(t0.AddHours(rto), zone)}" : "sans RTO cible");
                line += s.RecoveredAt is { } at
                    ? $" ; repris le {Stamp(at, zone)}" + (s.RecoveryHours is { } h ? $", en {Hours(h)}" : "") + (s.Partial ? ", reprise partielle" : ", reprise complète")
                    : s.State == "non repris" ? " ; non repris, on y a renoncé"
                    : $" ; état : {s.State}" + (s.ProjectedAt is { } projected
                        ? $", reprise projetée le {Stamp(projected, zone)}{(s.Incomplete ? " (une étape restante n'a pas de durée prévue : projection incomplète)" : "")}" : "");
                b.AppendLine(line);
            }
        }
        else b.AppendLine("Opération conduite sans plan d'exécution : un départ, un journal, une fin.");
        b.AppendLine().AppendLine("Dernières entrées du journal, de la plus ancienne à la plus récente :");
        Log(b, log.OrderByDescending(l => l.At).ThenByDescending(l => l.Id).Take(SituationLog), zone);
        var hosts = steps.Where(s => s.ConfigurationItemId is not null && ExercisePlan.Name(s, scope) == s.Title).Select(s => s.Title).Distinct().ToList();
        return new ExerciseDraftSources(b.ToString().TrimEnd(), PeopleOf(e, log).Concat(steps.SelectMany(s => new[] { s.AssigneeId, s.AssigneeDisplayName })
            .Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(), hosts, Citable(e), zone.Id);
    }

    /// <summary>
    /// SCM-50, retour d'expérience : le résultat et les objectifs, la participation, les mesures et les écarts de chaque
    /// service, l'issue des étapes, le journal et les constats.
    /// </summary>
    public static ExerciseDraftSources Feedback(ContinuityExercise e, IReadOnlyList<ExerciseStep> steps, IReadOnlyList<ExerciseLogEntry> log,
        IReadOnlyList<ExerciseFinding> findings, TimeZoneInfo zone)
    {
        var scope = ReaderScope(e.PerimeterId);
        var b = Head(e, zone);
        if (e.PerformedOn is { } on) b.AppendLine($"Réalisé le : {Day(on)}" + (e.DurationHours is { } d ? $" · Durée : {Hours(d)}" : ""));
        if (e.StartedAt is { } t0) b.AppendLine($"Départ de l'opération (T0) : {Stamp(t0, zone)}" + (e.EndedAt is { } end ? $" · Fin : {Stamp(end, zone)}" : ""));
        b.AppendLine($"Résultat au regard des objectifs : {Or(e.Result)}");
        b.AppendLine("Scénario :").AppendLine(Or(Cut(e.Description, FieldMax)));
        b.AppendLine("Objectifs :").AppendLine(Or(Cut(e.Objectives, FieldMax)));
        var noted = e.Participants.Count(p => p.Present is not null);
        b.AppendLine($"Participants désignés : {e.Participants.Count}" + (noted > 0 ? $", dont présents : {e.Participants.Count(p => p.Present == true)}" : ""));
        if (e.Services.Count > 0) b.AppendLine().AppendLine("Services visés :");
        foreach (var s in e.Services.Where(s => s.Service is not null).OrderBy(s => s.Service!.Title))
        {
            var line = $"- {s.Service!.Reference} {s.Service.Title} — criticité {s.Service.Criticality}, {Targets(s.Service.RtoHours, s.Service.RpoHours)}";
            if (s.NotRecovered) line += $" ; non repris : {Or(s.NotRecoveredReason)}";
            else if (s.RecoveryHours is { } measured)
                line += $" ; temps de reprise mesuré {Hours(measured)}" + (s.DataLossHours is { } loss ? $", perte de données constatée {Hours(loss)}" : "")
                    + (s.EstimatedHours is { } estimated ? $", durée estimée {Hours(estimated)}" : "")
                    + (s.Partial ? $", reprise partielle ({Or(s.RecoveryComment)})" : "");
            b.AppendLine(line);
            foreach (var gap in ExerciseMeasures.Gaps(s)) b.AppendLine($"  Écart : {gap}");
        }
        if (steps.Count > 0)
        {
            var inScope = steps.Where(s => s.Status != ExerciseStep.Excluded).ToList();
            b.AppendLine().AppendLine($"Plan d'exécution : {inScope.Count} étapes, {inScope.Count(s => s.Status == "Faite")} faites, "
                + $"{inScope.Count(s => s.Status == "En échec")} en échec, {inScope.Count(s => s.Status == "Non réalisée")} non réalisées");
            void Named(string title, IEnumerable<ExerciseStep> list, Func<ExerciseStep, string> more)
            {
                var items = ExercisePlan.InOrder(list).ToList();
                if (items.Count == 0) return;
                b.AppendLine($"{title} :");
                foreach (var s in items) b.AppendLine($"- {ExercisePlan.Name(s, scope)}{more(s)}");
            }
            Named("Étapes en échec", inScope.Where(s => s.Status == "En échec"), s => s.Attempts > 1 ? $" ({s.Attempts} tentatives)" : "");
            Named("Étapes non réalisées", inScope.Where(s => s.Status == "Non réalisée"), _ => "");
            Named("Étapes ajoutées en cours d'opération", inScope.Where(s => s.AddedDuringOperation),
                s => s.ConfigurationItemId is not null ? " (dépendance découverte)" : "");
            Named("Étapes lancées avant leurs prérequis", inScope.Where(s => s.BeforePrerequisites), _ => "");
            Named("Durées à revoir", inScope.Where(s => s.DurationReview == ExerciseStep.ToReview && s.MeasuredHours is not null && s.PlannedHours is not null),
                s => $" : durée mesurée {Hours(s.MeasuredHours!.Value)}, durée prévue {Hours(s.PlannedHours!.Value)}");
        }
        b.AppendLine().AppendLine("Journal de l'opération, de la plus ancienne entrée à la plus récente :");
        Log(b, log.OrderByDescending(l => l.At).ThenByDescending(l => l.Id).Take(FeedbackLog), zone);
        b.AppendLine().AppendLine("Constats :");
        if (findings.Count == 0) b.AppendLine("(aucun)");
        foreach (var f in findings.OrderBy(f => f.Id))
            b.AppendLine($"- [{f.Severity}] {Cut(f.Text, LineMax)}" + (f.FollowUp is null ? " (sans suite)" : $" (suite : {f.FollowUp}{(f.LinkedReference is null ? "" : $" {f.LinkedReference}")})"));
        var records = Citable(e);
        records.AddRange(findings.Where(f => f.LinkedReference is not null && f.LinkedType is not null && f.LinkedId is not null)
            .Select(f => new DraftCitable(f.LinkedReference!, f.LinkedType!, f.LinkedId!.Value)));
        var hosts = steps.Where(s => s.ConfigurationItemId is not null && ExercisePlan.Name(s, scope) == s.Title).Select(s => s.Title).Distinct().ToList();
        return new ExerciseDraftSources(b.ToString().TrimEnd(), PeopleOf(e, log), hosts, records.DistinctBy(r => r.Reference).ToList(), zone.Id);
    }

    /// <summary>
    /// Les constats des exercices précédents, sources d'un scénario : ceux des derniers exercices Réalisés ou Clos que le
    /// demandeur voit et qui visaient l'un des mêmes services — ou, pour un exercice sans service visé, du même périmètre.
    /// </summary>
    public static async Task<List<PreviousFinding>> PreviousAsync(AppDbContext db, ContinuityExercise e, PerimeterScope requester)
    {
        var aimed = e.Services.Select(s => s.ServiceId).ToList();
        var candidates = await db.ContinuityExercises.AsNoTracking()
            .Where(x => x.Id != e.Id && (x.Status == "Réalisé" || x.Status == "Clos")
                && (aimed.Count == 0 ? x.PerimeterId == e.PerimeterId : x.Services.Any(s => aimed.Contains(s.ServiceId))))
            .OrderByDescending(x => x.PerformedOn).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.Reference, x.PerimeterId, x.PerformedOn }).Take(50).ToListAsync();
        var kept = candidates.Where(x => requester.Sees(x.PerimeterId)).Take(PreviousExercises).ToList();
        var ids = kept.Select(x => x.Id).ToList();
        var findings = await db.ExerciseFindings.AsNoTracking().Where(f => ids.Contains(f.ExerciseId)).OrderBy(f => f.Id).ToListAsync();
        return kept.SelectMany(x => findings.Where(f => f.ExerciseId == x.Id)
                .Select(f => new PreviousFinding(x.Reference, x.PerformedOn, f.Severity, f.Text, f.FollowUp, f.LinkedReference)))
            .Take(PreviousFindings).ToList();
    }
}

/// <summary>
/// SCM-50, SCM-51, OPT-13 : le conteneur lit les sources d'une demande ouverte de la continuité, avec les droits du
/// demandeur gardés à la demande (RED-03). L'exercice hors de ses périmètres : 404 ; l'exercice n'est plus dans l'état que
/// la tâche demande, ou la demande est finie : 409.
/// </summary>
[ApiController]
[Route("internal/assisted-drafting/requests/{id:int}/exercise")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedDrafting)]
public class InternalExerciseDraftingController(AppDbContext db, OrganisationClock clock) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(int id)
    {
        await AssistedDrafting.ExpireStaleAsync(db, await AssistedDraftingSettings.ReadAsync(db));
        var r = await db.AssistedDraftingRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null || !ExerciseDrafts.Tasks.Contains(r.Task)) return NotFound();
        if (!AssistedDraftingRequest.ActiveStatuses.Contains(r.Status))
            return Conflict(new { message = $"Demande {r.Status.ToLowerInvariant()} : plus rien à y faire." });
        var requester = r.RequesterScope();
        var e = await db.ContinuityExercises.AsNoTracking().Include(x => x.Participants).Include(x => x.Services).ThenInclude(s => s.Service)
            .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == r.TargetId);
        if (e is null || !requester.Sees(e.PerimeterId)) return NotFound();
        if (ExerciseDrafts.Ineligible(r.Task, e) is { } refused) return Conflict(new { message = refused });

        var zone = clock.Zone;
        if (r.Task == AssistedDraftingTasks.ExerciseScenario)
        {
            var services = e.Services.Where(s => s.Service is not null).Select(s => s.Service!).OrderBy(s => s.Title).ToList();
            var cards = await Resilience.PreparationAsync(db, ExerciseDrafts.ReaderScope(e.PerimeterId), services, clock.Today);
            var proofs = await ExerciseProofs.LastAsync(db, services.Select(s => s.Id).ToList());
            var rows = services.Zip(cards).Select(x => (ReconstructionCapacity.Of(x.First, x.Second, proofs.GetValueOrDefault(x.First.Id), clock.Today), x.Second)).ToList();
            return Ok(ExerciseDrafts.Scenario(e, rows, await ExerciseDrafts.PreviousAsync(db, e, requester), zone));
        }
        var steps = await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == e.Id).ToListAsync();
        var log = await db.ExerciseLogEntries.AsNoTracking().Where(l => l.ExerciseId == e.Id).OrderByDescending(l => l.At).ThenByDescending(l => l.Id)
            .Take(ExerciseDrafts.FeedbackLog).ToListAsync();
        if (r.Task == AssistedDraftingTasks.SituationReport) return Ok(ExerciseDrafts.Situation(e, steps, log, clock.UtcNow, zone));
        var findings = await db.ExerciseFindings.AsNoTracking().Where(f => f.ExerciseId == e.Id).ToListAsync();
        return Ok(ExerciseDrafts.Feedback(e, steps, log, findings, zone));
    }
}
