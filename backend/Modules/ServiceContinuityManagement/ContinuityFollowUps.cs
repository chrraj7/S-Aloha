using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Une ligne de la console tirée de la continuité : l'objet qu'elle ouvre, ce qu'elle dit, son périmètre et, quand elle
/// revient à quelqu'un, qui (organisateur d'un exercice, responsable d'un service, intervenant d'une étape, propriétaire d'un CI).
/// </summary>
public record ContinuityFollowUp(string Type, int Id, string Reference, string Title, string Status, int PerimeterId, string? OwnerType = null, string? OwnerId = null);

/// <summary>Ce que la continuité apporte à la console, avant le tri par lecteur : Urgent, Mon travail, Relances.</summary>
public record ContinuityFollowUpSet(List<ContinuityFollowUp> Urgent, List<ContinuityFollowUp> Preparing, List<ContinuityFollowUp> LateExercises,
    List<ContinuityFollowUp> Services, List<ContinuityFollowUp> Perimeters, List<ContinuityFollowUp> Steps, List<ContinuityFollowUp> Durations,
    List<ContinuityFollowUp> Projected, List<ContinuityFollowUp> Preparation, List<ContinuityFollowUp> PreparationFollowed,
    List<ContinuityFollowUp> OfflineKits);

/// <summary>SCM-21, SCM-22, SCM-37 et console de la pratique : ce qui est à exercer, à préparer, en retard, à confirmer.</summary>
public static class ContinuityFollowUps
{
    /// <summary>Objet sans fiche : la ligne d'un périmètre sans exercice de crise mène au programme annuel.</summary>
    public const string ProgrammeType = "continuity-programme";
    /// <summary>Objet sans fiche : la ligne des points de préparation à revoir mène à la page de préparation.</summary>
    public const string PreparationType = "continuity-preparation";
    /// <summary>Objet sans fiche : la ligne d'un dossier hors ligne trop ancien mène à la page du dossier.</summary>
    public const string OfflineKitType = "continuity-offline-kit";
    private static readonly string[] Done = ["Réalisé", "Clos"];
    private static string Day(DateTime d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Une ligne par objet : ce qu'un même exercice, service ou CI attend tient sur sa ligne, dans l'ordre reçu.</summary>
    public static List<ContinuityFollowUp> Merged(IEnumerable<ContinuityFollowUp> rows) =>
        rows.GroupBy(x => (x.Type, x.Id)).Select(g => g.First() with { Status = string.Join(" ; ", g.Select(x => x.Status).Distinct()) }).ToList();

    /// <summary>SCM-21, SCM-27 : un service de cette criticité n'est-il couvert que par une épreuve, à un format mesuré ?</summary>
    public static bool RequiresProof(string criticality, string setting) => setting switch
    {
        "Toutes" => true,
        "Moyenne et Élevée" => criticality is "Moyenne" or "Élevée",
        "Élevée" => criticality == "Élevée",
        _ => false,
    };

    /// <summary>
    /// SCM-21 : ce qui manque à la couverture d'un service sur 12 mois, ou null s'il est couvert. <paramref name="lastMeasured"/>
    /// et <paramref name="lastTable"/> : sa dernière Reprise réalisée depuis 12 mois, à un format mesuré et Sur table.
    /// </summary>
    public static string? Uncovered(string criticality, string setting, DateTime? lastMeasured, DateTime? lastTable) =>
        lastMeasured is not null ? null
        : lastTable is null ? "À exercer : aucune Reprise depuis 12 mois"
        : RequiresProof(criticality, setting) ? $"À exercer : Reprise Sur table le {Day(lastTable.Value)}, une épreuve est attendue" : null;

    public static async Task<ContinuityFollowUpSet> ComputeAsync(AppDbContext db, DateTime today, DateTime now, TimeZoneInfo? zone = null)
    {
        var settings = await ContinuitySettings.ReadAsync(db);
        var year = today.AddMonths(-12);
        var exercises = await db.ContinuityExercises.AsNoTracking().Include(e => e.Services).ThenInclude(s => s.Service)
            .Where(e => e.Status != "Annulé" && (e.Status != "Clos" || e.PerformedOn > year)).AsSplitQuery().ToListAsync();
        ContinuityFollowUp Of(ContinuityExercise e, string status) => new("exercise", e.Id, e.Reference, e.Title, status, e.PerimeterId, e.OwnerType, e.OwnerId);

        // SCM-22 : à préparer (à 7 jours ou moins), en retard (date prévue passée), retour d'expérience en retard.
        var preparing = exercises.Where(e => e.Status == "Planifié" && e.PlannedOn >= today && e.PlannedOn <= today.AddDays(7))
            .Select(e => Of(e, $"À préparer : prévu le {Day(e.PlannedOn!.Value)}")).ToList();
        var late = exercises.Where(e => e.Status is "Planifié" or "Préparé" && e.PlannedOn < today)
            .Select(e => Of(e, $"En retard : prévu le {Day(e.PlannedOn!.Value)}")).ToList();
        late.AddRange(exercises.Where(e => e.Status == "Réalisé" && e.PerformedOn < today.AddDays(-settings.FeedbackDays))
            .Select(e => Of(e, $"Retour d'expérience en retard : réalisé le {Day(e.PerformedOn!.Value)}")));

        // Urgent : activations réelles en cours ; opérations dont un service est en risque ou dépassé (SCM-25). Mes étapes.
        var running = exercises.Where(e => e.Status == "En cours").ToList();
        var runningIds = running.Select(e => e.Id).ToList();
        var steps = runningIds.Count == 0 ? [] : await db.ExerciseSteps.AsNoTracking().Where(s => runningIds.Contains(s.ExerciseId)).ToListAsync();
        var everything = new PerimeterScope(true, new Dictionary<int, string>());
        var urgent = new List<ContinuityFollowUp>();
        var projected = new List<ContinuityFollowUp>();
        foreach (var e in running)
        {
            var atRisk = !e.Measured ? [] : ExerciseConductTable.Of(e, steps.Where(s => s.ExerciseId == e.Id).ToList(), now, everything).Services
                .Where(s => s.State is "en risque" or "dépassé").ToList();
            // SCM-23 : une ligne par service, pour le notifier une fois.
            projected.AddRange(atRisk.Select(s => Of(e, $"Reprise projetée au-delà du RTO cible : {s.Reference} {s.Title}")));
            if (atRisk.Count > 0) urgent.Add(Of(e, $"Opération en cours : {string.Join(", ", atRisk.Select(s => $"{s.Title} {s.State}"))}"));
            else if (e.Format == ContinuityExercise.RealActivation) urgent.Add(Of(e, "Activation réelle en cours"));
        }
        var mySteps = steps.Where(s => s.AssigneeId is not null && s.Status is ExerciseStep.Todo or "En cours" or "En échec").Select(s =>
        {
            var e = running.First(x => x.Id == s.ExerciseId);
            return new ContinuityFollowUp("exercise", e.Id, e.Reference, e.Title, $"Étape {s.Status.ToLowerInvariant()} : {s.Title}",
                e.PerimeterId, "User", s.AssigneeId);
        }).ToList();

        // SCM-21 : couverture à 12 mois des services En service avec un RTO cible ; périmètres sans Crise réalisée.
        var realized = exercises.Where(e => Done.Contains(e.Status) && e.PerformedOn > year).ToList();
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service" && s.RtoHours != null).OrderBy(s => s.Title).ToListAsync();
        var followed = new List<ContinuityFollowUp>();
        foreach (var s in services)
        {
            var mine = realized.Where(e => e.Type == "Reprise" && e.Services.Any(x => x.ServiceId == s.Id)).ToList();
            var gap = Uncovered(s.Criticality, settings.ProofCriticality, mine.Where(e => e.Measured).Max(e => e.PerformedOn), mine.Where(e => !e.Measured).Max(e => e.PerformedOn));
            if (gap is not null) followed.Add(new ContinuityFollowUp("service", s.Id, s.Reference, s.Title, gap, s.PerimeterId, s.OwnerType, s.OwnerId));
        }
        // SCM-37 : preuves à confirmer des services dont la dernière épreuve vaut preuve (complète, dans les cibles, de moins de 12 mois).
        var proofs = (await ExerciseProofs.LastAsync(db, services.Select(s => s.Id).ToList()))
            .Where(p => services.First(s => s.Id == p.Key) is var s && p.Value.Complete && p.Value.PerformedOn > year
                        && !(p.Value.RecoveryHours > s.RtoHours) && !(p.Value.DataLossHours > s.RpoHours)).ToDictionary(p => p.Key, p => p.Value);
        foreach (var (id, causes) in await ExerciseProofs.CausesAsync(db, proofs))
        {
            if (causes.Count == 0) continue;
            var s = services.First(x => x.Id == id);
            followed.Add(new ContinuityFollowUp("service", s.Id, s.Reference, s.Title, $"Preuve à confirmer : {string.Join(", ", causes.Select(c => c.Reference))}",
                s.PerimeterId, s.OwnerType, s.OwnerId));
        }
        var perimeters = (await db.Perimeters.AsNoTracking().Where(p => p.DeletedAt == null).Select(p => new { p.Id, p.Name }).ToListAsync())
            .Where(p => !realized.Any(e => e.Type == "Crise" && e.PerimeterId == p.Id))
            .Select(p => new ContinuityFollowUp(ProgrammeType, p.Id, p.Name, "Aucun exercice de crise réalisé depuis 12 mois", "Crise à exercer", p.Id)).ToList();

        // SCM-41 : points de préparation à revoir, une ligne par périmètre — ceux qui tiennent leur état, puis ceux qui
        // suivent celui de l'organisation.
        var names = await db.Perimeters.AsNoTracking().Where(p => p.DeletedAt == null).Select(p => new { p.Id, p.Name }).ToListAsync();
        var preparation = new List<ContinuityFollowUp>();
        var followers = new List<ContinuityFollowUp>();
        var toReview = new Dictionary<int, string?>();
        foreach (var p in names)
        {
            var holder = PreparationStates.Holder(p.Id, settings);
            if (!toReview.TryGetValue(holder, out var which))
            {
                var stale = (await PreparationStates.ReadAsync(db, holder, today, false)).Where(x => x.Effective == PreparationState.ToReview).ToList();
                var text = string.Join(", ", stale.Select(x => x.Reference == "" ? x.Title : $"{x.Reference} {x.Title}"));
                toReview[holder] = which = stale.Count == 0 ? null : $"{stale.Count} à revoir : {(text.Length > 150 ? text[..150] + "…" : text)}";
            }
            if (which is null) continue;
            (holder == p.Id ? preparation : followers).Add(new ContinuityFollowUp(PreparationType, p.Id, p.Name,
                holder == p.Id ? "Points de préparation à revoir" : "Points de préparation à revoir, dans l'état de l'organisation que ce périmètre suit", which, p.Id));
        }

        // SCM-42 : dossier hors ligne plus ancien que l'âge réglé ; jamais produit, pour un périmètre qui porte un service En service.
        var lastKits = (await db.OfflineKitExports.AsNoTracking().GroupBy(x => x.PerimeterId).Select(g => new { PerimeterId = g.Key, At = g.Max(x => x.ProducedAt) }).ToListAsync())
            .ToDictionary(x => x.PerimeterId, x => x.At);
        var withServices = (await db.Services.AsNoTracking().Where(s => s.Status == "En service").Select(s => s.PerimeterId).Distinct().ToListAsync()).ToHashSet();
        var kits = new List<ContinuityFollowUp>();
        foreach (var p in names)
        {
            if (!lastKits.TryGetValue(p.Id, out var at))
            {
                if (withServices.Contains(p.Id)) kits.Add(new ContinuityFollowUp(OfflineKitType, p.Id, p.Name, "Dossier de reconstruction hors ligne", "Jamais produit", p.Id));
                continue;
            }
            var age = (int)(today - Core.Organisation.OrganisationClock.TodayIn(zone ?? TimeZoneInfo.Utc, at)).TotalDays;
            if (age > settings.OfflineKitDays)
                kits.Add(new ContinuityFollowUp(OfflineKitType, p.Id, p.Name, "Dossier de reconstruction hors ligne", $"Produit il y a {age} jours (au plus {settings.OfflineKitDays}) : à produire de nouveau", p.Id));
        }

        // SCM-17 : durées mesurées à revoir, pour le propriétaire du CI.
        var durations = await db.ExerciseSteps.AsNoTracking().Where(s => s.DurationReview == ExerciseStep.ToReview && s.ConfigurationItemId != null)
            .Join(db.ConfigurationItems.AsNoTracking(), s => s.ConfigurationItemId, c => c.Id, (s, c) => new { s.MeasuredHours, c.Id, c.Reference, c.Title, c.PerimeterId, c.OwnerType, c.OwnerId })
            .ToListAsync();
        return new ContinuityFollowUpSet(urgent, preparing, late, followed, perimeters, mySteps,
            durations.Select(d => new ContinuityFollowUp("ci", d.Id, d.Reference, d.Title,
                $"Durée de reconstruction : {d.MeasuredHours?.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR"))} h mesurées, à revoir", d.PerimeterId, d.OwnerType, d.OwnerId)).ToList(), projected, preparation, followers, kits);
    }
}
