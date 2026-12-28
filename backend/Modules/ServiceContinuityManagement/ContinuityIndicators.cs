using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ContinualImprovement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

public record LevelCount(int Level, string Name, int Count);
public record LabelCount(string Label, int Count, int? Followed = null);
public record ProofDependencies(int Id, string Reference, string Title, int Count);

/// <summary>
/// SCM-33 : les indicateurs de la continuité (§ 8 de la pratique). À date : indice, couverture, durées révisées ; sur
/// l'année de la fin de période : réalisation du programme ; sur la période, par date de réalisation : le reste.
/// </summary>
public record ContinuityIndicatorsView(
    int? Index, int? HighIndex, IReadOnlyList<LevelCount> ByLevel,
    int Year, int Planned, int Realized, double? ProgrammeRate,
    int WithTarget, int Covered, int Proven, double? CoverageRate,
    int Validations, double? ValidationMedianMinutes, double? ValidationMaxMinutes,
    int Proofs, int RecoveriesMeasured, int RtoHeld, double? RtoHeldRate, double? MarginMedianPercent, double? MarginMaxPercent,
    int DiscoveredDependencies, IReadOnlyList<ProofDependencies> DiscoveredByProof,
    int DurationsFlagged, int DurationsRetained, int DurationsDismissed, double? DurationsReviewedRate,
    int Closed, double? FeedbackAverageDays, double? FeedbackMaxDays,
    int Findings, int FindingsFollowed, double? FindingsFollowedRate, IReadOnlyList<LabelCount> FindingsBySeverity, IReadOnlyList<LabelCount> FindingsByFollowUp,
    int ParticipantsDesignated, int ParticipantsPresent, double? ParticipationRate,
    int OpenFindings, int LateFollowUps,
    double? PreparationPercent, int? PreparationReady, int? PreparationTotal, int? OfflineKitAgeDays);

public static class ContinuityIndicators
{
    private static readonly string[] Done = ["Réalisé", "Clos"];
    public static double? Pct(int part, int total) => total == 0 ? null : Math.Round(100.0 * part / total, 1);

    /// <summary>Médiane : la valeur du milieu, ou la moyenne des deux du milieu ; null sans valeur.</summary>
    public static double? Median(IEnumerable<double> values)
    {
        var v = values.Order().ToList();
        return v.Count == 0 ? null : Math.Round(v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2, 1);
    }

    /// <summary>
    /// SCM-33 : les reprises mesurées des épreuves — tout service visé qui porte un temps de reprise mesuré, que la
    /// reprise ait été prononcée en conduite (SCM-14) ou enregistrée à une réalisation sans conduite (SCM-05).
    /// </summary>
    public static List<ExerciseService> MeasuredRecoveries(IEnumerable<ExerciseService> aimed) => aimed.Where(s => s.RecoveryHours is not null).ToList();

    /// <summary>
    /// Les indicateurs du champ : <paramref name="perimeters"/>, ou tout quand il est null. La période va de
    /// <paramref name="from"/> à <paramref name="to"/> exclu, en jours du calendrier.
    /// </summary>
    public static async Task<ContinuityIndicatorsView> ComputeAsync(AppDbContext db, PerimeterScope scope, List<int>? perimeters, DateTime from, DateTime to, DateTime today,
        TimeZoneInfo? zone = null)
    {
        bool InField(int perimeterId) => perimeters is null || perimeters.Contains(perimeterId);
        var rows = await ReconstructionCapacity.RowsAsync(db, scope, perimeters, today);
        var settings = await ContinuitySettings.ReadAsync(db);

        var exercises = (await db.ContinuityExercises.AsNoTracking().Include(e => e.Participants).Include(e => e.Services).ThenInclude(s => s.Service)
            .Where(e => e.Status != "Annulé").AsSplitQuery().ToListAsync()).ToList();
        var mine = exercises.Where(e => InField(e.PerimeterId)).ToList();
        var year = to.AddDays(-1).Year;
        var planned = mine.Where(e => (e.PlannedOn ?? e.PerformedOn)?.Year == year).ToList();
        var period = mine.Where(e => Done.Contains(e.Status) && e.PerformedOn >= from && e.PerformedOn < to).ToList();
        var proofs = period.Where(e => e.Measured).ToList();

        // Couverture (SCM-21) : les services En service du champ avec un RTO cible ; une Reprise réalisée depuis 12 mois, où qu'elle ait été organisée.
        var limit = today.AddMonths(-12);
        var recent = exercises.Where(e => e.Type == "Reprise" && Done.Contains(e.Status) && e.PerformedOn > limit).ToList();
        var services = await db.Services.AsNoTracking().Where(s => s.Status == "En service" && s.RtoHours != null).ToListAsync();
        int withTarget = 0, covered = 0, proven = 0;
        foreach (var s in services.Where(s => InField(s.PerimeterId)))
        {
            var done = recent.Where(e => e.Services.Any(x => x.ServiceId == s.Id)).ToList();
            var measured = done.Where(e => e.Measured).Max(e => e.PerformedOn);
            withTarget++;
            if (ContinuityFollowUps.Uncovered(s.Criticality, settings.ProofCriticality, measured, done.Where(e => !e.Measured).Max(e => e.PerformedOn)) is null) covered++;
            if (measured is not null) proven++;
        }

        // Reprises des épreuves de la période : validation, RTO tenu, marge.
        var recoveries = MeasuredRecoveries(proofs.SelectMany(e => e.Services));
        // Le temps de validation n'existe que pour une reprise prononcée en conduite.
        var validations = recoveries.Where(s => s.RecoveredAt is not null && s.RestoredAt is not null && s.RecoveredAt >= s.RestoredAt).Select(s => (s.RecoveredAt!.Value - s.RestoredAt!.Value).TotalMinutes).ToList();
        var against = recoveries.Where(s => s.Service?.RtoHours is > 0).Select(s => (Hours: (double)s.RecoveryHours!.Value, Rto: (double)s.Service!.RtoHours!.Value)).ToList();
        var margins = against.Select(x => 100 * x.Hours / x.Rto).ToList();

        var ids = mine.Select(e => e.Id).ToList();
        var steps = await db.ExerciseSteps.AsNoTracking().Where(s => ids.Contains(s.ExerciseId) && ((s.AddedDuringOperation && s.ConfigurationItemId != null) || s.DurationReview != null))
            .Select(s => new { s.ExerciseId, s.AddedDuringOperation, s.ConfigurationItemId, s.DurationReview }).ToListAsync();
        var discovered = proofs.Select(e => new ProofDependencies(e.Id, e.Reference, e.Title, steps.Count(s => s.ExerciseId == e.Id && s.AddedDuringOperation && s.ConfigurationItemId != null)))
            .Where(p => p.Count > 0).OrderByDescending(p => p.Count).ThenBy(p => p.Reference).ToList();
        var reviews = steps.Where(s => s.DurationReview != null).ToList();
        int retained = reviews.Count(s => s.DurationReview == "Retenue"), dismissed = reviews.Count(s => s.DurationReview == "Écartée");

        // Retour d'expérience : un exercice Clos est figé, sa dernière modification est sa clôture.
        var closed = period.Where(e => e.Status == "Clos").Select(e => Math.Max(0, (e.UpdatedAt.Date - e.PerformedOn!.Value.Date).TotalDays)).ToList();

        var periodIds = period.Select(e => e.Id).ToList();
        var allFindings = await db.ExerciseFindings.AsNoTracking().Where(f => ids.Contains(f.ExerciseId)).ToListAsync();
        var findings = allFindings.Where(f => periodIds.Contains(f.ExerciseId)).ToList();
        // Suites en retard : améliorations reliées à un constat, échéance passée, ni Réalisées ni Abandonnées.
        var linked = allFindings.Where(f => f.LinkedType == "improvement" && f.LinkedId != null).Select(f => f.LinkedId!.Value).Distinct().ToList();
        var late = linked.Count == 0 ? 0 : await db.Improvements.AsNoTracking()
            .CountAsync(i => linked.Contains(i.Id) && i.DueDate < today && i.Status != "Réalisée" && i.Status != "Abandonnée");

        var participants = period.SelectMany(e => e.Participants).ToList();
        // Préparation (SCM-41, SCM-42) : d'un périmètre, ou de l'organisation pour l'ensemble ; sans objet sur plusieurs périmètres.
        PreparationRate? preparation = null;
        int? kitAge = null;
        if (perimeters is null or { Count: 1 })
        {
            var one = perimeters is [var only] ? only : Core.Perimeters.Perimeter.DefaultId;
            preparation = PreparationStates.Rate(await PreparationStates.ReadAsync(db, PreparationStates.Holder(one, settings), today, false));
            kitAge = (await OfflineKit.AgeAsync(db, one, today, zone ?? TimeZoneInfo.Utc)).AgeDays;
        }
        return new ContinuityIndicatorsView(
            ReconstructionCapacity.Index(rows), ReconstructionCapacity.Index(rows.Where(r => r.Criticality == "Élevée")),
            Enumerable.Range(0, 6).Select(l => new LevelCount(l, ReconstructionCapacity.LevelNames[l], rows.Count(r => r.Level == l))).ToList(),
            year, planned.Count, planned.Count(e => Done.Contains(e.Status)), Pct(planned.Count(e => Done.Contains(e.Status)), planned.Count),
            withTarget, covered, proven, Pct(covered, withTarget),
            validations.Count, Median(validations), validations.Count == 0 ? null : Math.Round(validations.Max(), 1),
            proofs.Count, against.Count, against.Count(x => x.Hours <= x.Rto), Pct(against.Count(x => x.Hours <= x.Rto), against.Count),
            Median(margins), margins.Count == 0 ? null : Math.Round(margins.Max(), 1),
            discovered.Sum(p => p.Count), discovered,
            reviews.Count, retained, dismissed, Pct(retained + dismissed, reviews.Count),
            closed.Count, closed.Count == 0 ? null : Math.Round(closed.Average(), 1), closed.Count == 0 ? null : closed.Max(),
            findings.Count, findings.Count(f => f.FollowUp != null), Pct(findings.Count(f => f.FollowUp != null), findings.Count),
            ExerciseFinding.Severities.Select(s => new LabelCount(s, findings.Count(f => f.Severity == s), findings.Count(f => f.Severity == s && f.FollowUp != null))).ToList(),
            findings.GroupBy(f => f.FollowUp ?? "Sans suite").OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => new LabelCount(g.Key, g.Count())).ToList(),
            participants.Count, participants.Count(p => p.Present == true), Pct(participants.Count(p => p.Present == true), participants.Count),
            allFindings.Count(f => f.FollowUp == null), late,
            preparation?.Percent, preparation?.Ready, preparation?.Total, kitAge);
    }
}
