using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>SCM-12 : plan d'exécution d'une Reprise mesurée, dressé depuis les cartes de ses services visés.</summary>
public static class ExercisePlan
{
    /// <summary>
    /// Dresse ou redresse le plan : une étape par CI des cartes des services visés, chaque CI une fois. Dans une vague, les
    /// étapes se classent par criticité du service le plus critique qu'elles servent, puis par RTO cible le plus court, puis
    /// par référence. Une étape qui existait garde son intervenant et sa mise hors champ ; l'étape d'un CI sorti des cartes
    /// disparaît ; les actions libres restent. Les changements sont suivis par le contexte, à enregistrer par l'appelant.
    /// </summary>
    public static async Task DressAsync(AppDbContext db, int exerciseId, IReadOnlyCollection<int> serviceIds)
    {
        var items = await Resilience.ExecutionPlanAsync(db, serviceIds);
        var services = await db.Services.AsNoTracking().Where(s => serviceIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Criticality, s.RtoHours }).ToDictionaryAsync(s => s.Id);
        var existing = await db.ExerciseSteps.Where(s => s.ExerciseId == exerciseId).ToListAsync();
        var byCi = existing.Where(s => s.ConfigurationItemId is not null).ToDictionary(s => s.ConfigurationItemId!.Value);

        foreach (var wave in items.GroupBy(i => i.Wave))
        {
            var ordered = wave
                .OrderByDescending(i => i.ServiceIds.Max(id => ReconstructionCapacity.Weight(services[id].Criticality)))
                .ThenBy(i => i.ServiceIds.Min(id => services[id].RtoHours ?? int.MaxValue))
                .ThenBy(i => i.Reference, StringComparer.Ordinal).ToList();
            for (var n = 0; n < ordered.Count; n++)
            {
                var item = ordered[n];
                if (!byCi.Remove(item.CiId, out var step))
                    db.ExerciseSteps.Add(step = new ExerciseStep { ExerciseId = exerciseId, ConfigurationItemId = item.CiId });
                var title = $"{item.Reference} {item.Title}";
                (step.CiPerimeterId, step.Title, step.Wave, step.Position, step.InCycle) =
                    (item.PerimeterId, title.Length > 250 ? title[..250] : title, item.Wave, n + 1, item.InCycle);
                (step.PlannedHours, step.ProcedureArticleId, step.ProcedureTitle, step.RecoverySite) =
                    (item.RebuildHours, item.ProcedureArticleId, item.ProcedureTitle is { Length: > 250 } t ? t[..250] : item.ProcedureTitle, item.RecoverySite);
                (step.ServiceIds, step.Prerequisites) = (item.ServiceIds.ToArray(), item.Prerequisites.ToArray());
            }
        }
        // Ce qui reste : les étapes de CI qui ne sont plus sur les cartes. En cours d'opération (activation réelle dont les
        // services changent), une étape déjà traitée ou une dépendance découverte ne disparaît pas.
        db.ExerciseSteps.RemoveRange(byCi.Values.Where(s => !s.AddedDuringOperation && s.Status is ExerciseStep.Todo or ExerciseStep.Excluded));
    }

    public static IOrderedEnumerable<ExerciseStep> InOrder(IEnumerable<ExerciseStep> steps) =>
        steps.OrderBy(s => s.Wave).ThenBy(s => s.Position).ThenBy(s => s.Id);

    private static bool Hidden(ExerciseStep s, PerimeterScope scope) => s.CiPerimeterId is { } p && !scope.Sees(p);
    /// <summary>Le nom d'une étape pour qui la lit (CAR-08).</summary>
    public static string Name(ExerciseStep s, PerimeterScope scope) => Hidden(s, scope) ? CmdbMap.Hidden : s.Title;

    /// <summary>SCM-13 : les étapes du plan dont dépend celle-ci, par le CI qu'elles portent.</summary>
    public static IEnumerable<ExerciseStep> Prerequisites(ExerciseStep s, IEnumerable<ExerciseStep> all) =>
        all.Where(x => x.ConfigurationItemId is { } ci && s.Prerequisites.Contains(ci));

    /// <summary>
    /// Une étape pour qui la lit : le CI d'un périmètre qu'il ne voit pas n'est pas décrit (CAR-08, SCM-03). Avec les
    /// autres étapes du plan (<paramref name="all"/>), elle nomme ses prérequis En échec (SCM-13).
    /// </summary>
    public static ExerciseStepView View(ExerciseStep s, PerimeterScope scope, IEnumerable<ExerciseStep>? all = null)
    {
        var hidden = Hidden(s, scope);
        var failed = all is null ? [] : Prerequisites(s, all).Where(x => x.Status == "En échec").Select(x => Name(x, scope)).ToList();
        return new ExerciseStepView(s.Id, hidden ? null : s.ConfigurationItemId, hidden ? CmdbMap.Hidden : s.Title, hidden,
            s.CiPerimeterId is null, s.Wave, s.InCycle, s.PlannedHours, hidden ? null : s.ProcedureArticleId, hidden ? null : s.ProcedureTitle,
            hidden ? null : s.RecoverySite, s.AssigneeId, s.AssigneeDisplayName, s.Status, s.ExclusionReason, s.ServiceIds, s.TestRecorded,
            s.StartedAt, s.EndedAt, s.Attempts, s.AddedDuringOperation, s.BeforePrerequisites, failed, s.EnteredAfterwards, s.MeasuredHours, s.DurationReview);
    }
}
