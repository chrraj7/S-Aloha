using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>Avancement d'une vague : étapes Faites sur celles du champ.</summary>
public record WaveProgress(int Wave, int Done, int Total);

/// <summary>
/// Un service visé au tableau de conduite (SCM-25) : temps écoulé depuis T0, reprise projetée, et son état — tenable, en
/// risque, dépassé, à valider, repris, non repris, ou sans RTO cible. <c>Incomplete</c> : une étape restante n'a pas de durée.
/// </summary>
public record ConductService(int Id, string Reference, string Title, string Criticality, int? RtoHours, decimal ElapsedHours, DateTime? ProjectedAt,
    bool Incomplete, string State, DateTime? RecoveredAt, decimal? RecoveryHours, bool Partial);

/// <summary>Un point de la courbe de rétablissement : à cet instant, la part des services visés repris, pondérée par leur criticité.</summary>
public record RecoveryPoint(DateTime At, int Share);

public record ConductTable(DateTime Now, int Done, int Total, IReadOnlyList<WaveProgress> Waves, IReadOnlyList<ExerciseStepView> Ready,
    IReadOnlyList<ExerciseStepView> Running, IReadOnlyList<ExerciseStepView> Late, IReadOnlyList<ExerciseStepView> Failed,
    IReadOnlyList<ConductService> Services, IReadOnlyList<RecoveryPoint> Curve);

/// <summary>SCM-25 : le tableau de conduite d'une opération, calculé à un instant donné.</summary>
public static class ExerciseConductTable
{
    private static bool Settled(ExerciseStep s) => s.Status is "Faite" or ExerciseStep.Excluded;

    /// <summary>Durée restante d'une étape : sa durée prévue ; En cours, moins la durée écoulée, jamais négative ; null sans durée prévue.</summary>
    public static decimal? Remaining(ExerciseStep s, DateTime now) => s.PlannedHours is not { } planned ? null
        : s.Status == "En cours" && s.StartedAt is { } started ? Math.Max(0, planned - (decimal)(now - started).TotalHours) : planned;

    public static ConductTable Of(ContinuityExercise e, IReadOnlyList<ExerciseStep> steps, DateTime now, PerimeterScope scope)
    {
        var t0 = e.StartedAt ?? now;
        var inScope = steps.Where(s => s.Status != ExerciseStep.Excluded).ToList();
        var ordered = ExercisePlan.InOrder(inScope).ToList();
        ExerciseStepView View(ExerciseStep s) => ExercisePlan.View(s, scope, steps);
        var byCi = steps.Where(s => s.ConfigurationItemId is not null).ToDictionary(s => s.ConfigurationItemId!.Value);

        // Fin au plus tôt de chaque étape restante, en heures depuis maintenant : sa durée restante après celle de ses prérequis.
        var finish = new Dictionary<int, (decimal Hours, bool Incomplete)>();
        (decimal Hours, bool Incomplete) Finish(ExerciseStep s, HashSet<int> path)
        {
            if (Settled(s) || s.Status == "Non réalisée") return (0, false);
            if (finish.TryGetValue(s.Id, out var known)) return known;
            // Un cycle de dépendances : aucun ordre entre ses étapes, chacune ne compte que pour elle.
            if (!path.Add(s.Id)) return (0, false);
            var before = s.Prerequisites.Where(byCi.ContainsKey).Select(ci => Finish(byCi[ci], path)).ToList();
            path.Remove(s.Id);
            var own = Remaining(s, now);
            return finish[s.Id] = ((own ?? 0) + before.Select(b => b.Hours).DefaultIfEmpty(0).Max(), own is null || before.Any(b => b.Incomplete));
        }

        var services = e.Services.Where(s => s.Service is not null).OrderBy(s => s.Service!.Title).Select(s =>
        {
            var mine = inScope.Where(x => x.ServiceIds.Contains(s.ServiceId)).ToList();
            var chains = mine.Select(x => Finish(x, [])).ToList();
            var remaining = chains.Select(c => c.Hours).DefaultIfEmpty(0).Max();
            var incomplete = chains.Any(c => c.Incomplete);
            var deadline = s.Service!.RtoHours is { } rto ? t0.AddHours(rto) : (DateTime?)null;
            DateTime? projected = s.RecoveredAt is null && !s.NotRecovered ? now.AddHours((double)remaining) : null;
            var state = s.RecoveredAt is not null ? "repris"
                : s.NotRecovered ? "non repris"
                : deadline is null ? "sans RTO cible"
                : now >= deadline ? "dépassé"
                : mine.Count > 0 && mine.All(Settled) ? "à valider"
                : projected <= deadline ? "tenable" : "en risque";
            return new ConductService(s.ServiceId, s.Service.Reference, s.Service.Title, s.Service.Criticality, s.Service.RtoHours,
                Math.Round((decimal)(now - t0).TotalHours, 1), projected, incomplete, state, s.RecoveredAt, s.RecoveryHours, s.Partial);
        }).ToList();

        // Courbe de rétablissement : à chaque reprise, la part des services visés repris, pondérée par leur criticité (poids de SCM-35).
        var weights = e.Services.Where(s => s.Service is not null).ToDictionary(s => s.ServiceId, s => ReconstructionCapacity.Weight(s.Service!.Criticality));
        var total = weights.Values.Sum();
        var curve = new List<RecoveryPoint> { new(t0, 0) };
        var gained = 0;
        foreach (var s in e.Services.Where(s => s.RecoveredAt is not null && weights.ContainsKey(s.ServiceId)).OrderBy(s => s.RecoveredAt))
        {
            gained += weights[s.ServiceId];
            curve.Add(new RecoveryPoint(s.RecoveredAt!.Value, total == 0 ? 0 : (int)Math.Round(100m * gained / total, MidpointRounding.AwayFromZero)));
        }

        return new ConductTable(now, inScope.Count(s => s.Status == "Faite"), inScope.Count,
            inScope.GroupBy(s => s.Wave).OrderBy(g => g.Key).Select(g => new WaveProgress(g.Key, g.Count(s => s.Status == "Faite"), g.Count())).ToList(),
            // Prêtes : À faire, tous leurs prérequis Faits ou hors champ, dans l'ordre du plan.
            ordered.Where(s => s.Status == ExerciseStep.Todo && ExercisePlan.Prerequisites(s, steps).All(Settled)).Select(View).ToList(),
            ordered.Where(s => s.Status == "En cours").Select(View).ToList(),
            // En retard : En cours, la durée écoulée au-delà de la durée prévue.
            ordered.Where(s => s.Status == "En cours" && s.PlannedHours is { } p && s.StartedAt is { } st && (decimal)(now - st).TotalHours > p).Select(View).ToList(),
            ordered.Where(s => s.Status == "En échec").Select(View).ToList(), services, curve);
    }
}
