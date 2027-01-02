using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>SCM-06 : tests de restauration qu'enregistre la réalisation d'une Reprise mesurée, conduite ou non.</summary>
public static class ExerciseRestorationTests
{
    /// <summary>Ce qu'il faut d'un CI pour dire qui peut y enregistrer un test (CAR-17).</summary>
    public record TestedCi(int Id, int PerimeterId, string? OwnerType, string? OwnerId);

    /// <summary>
    /// Un test par étape Faite (Réussi) ou En échec (Échoué) qui porte un CI, daté par <paramref name="dayOf"/>, qui cite
    /// l'exercice ; l'exercice est relié au CI. <paramref name="allowed"/> dit si le test peut être enregistré sur ce CI pour
    /// cette étape (CAR-17 : propriétaire du CI ou gestionnaire de son périmètre) ; sinon l'étape le dit (« test non
    /// enregistré »). Les changements sont suivis par le contexte, à enregistrer par l'appelant.
    /// </summary>
    public static async Task RecordAsync(AppDbContext db, ContinuityExercise e, List<ExerciseStep> steps, Func<ExerciseStep, DateTime> dayOf,
        Func<TestedCi, ExerciseStep, Task<bool>> allowed, string actor, string actorDisplay)
    {
        var tested = steps.Where(s => s.ConfigurationItemId is not null && s.Status is "Faite" or "En échec").ToList();
        var ids = tested.Select(s => s.ConfigurationItemId!.Value).ToList();
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id))
            .Select(c => new TestedCi(c.Id, c.PerimeterId, c.OwnerType, c.OwnerId)).ToDictionaryAsync(c => c.Id);
        var linked = (await db.ItemLinks.Where(l => l.FromType == "exercise" && l.FromId == e.Id && l.ToType == "ci").Select(l => l.ToId).ToListAsync()).ToHashSet();
        foreach (var step in tested)
        {
            var ci = cis[step.ConfigurationItemId!.Value];
            step.TestRecorded = await allowed(ci, step);
            if (step.TestRecorded != true) continue;
            db.RestorationTests.Add(new RestorationTest
            {
                ConfigurationItemId = ci.Id, TestedOn = dayOf(step), Result = step.Status == "Faite" ? "Réussi" : "Échoué",
                Comment = $"Exercice {e.Reference} : {e.Title}", RecordedBy = actor, RecordedByDisplayName = actorDisplay,
                ExerciseStepId = step.Id,
            });
            if (linked.Add(ci.Id)) db.ItemLinks.Add(new ItemLink { FromType = "exercise", FromId = e.Id, ToType = "ci", ToId = ci.Id, CreatedBy = actor });
        }
    }
}
