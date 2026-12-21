using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Organisation;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Core.Records;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Réalisation d'un exercice sans conduite (F20, étape 2c : SCM-05) et tests de restauration qu'elle enregistre (SCM-06).
/// </summary>
[ApiController]
[Route("api/continuity-exercises/{id:int}")]
[Authorize(Policy = "User")]
public class ExerciseRealizationController(AppDbContext db, PerimeterAccess access, OrganisationClock clock) : ControllerBase
{
    private static readonly string[] Outcomes = ["Faite", "En échec", ExerciseStep.Excluded];

    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    /// <summary>
    /// SCM-05 : Préparé → Réalisé, par l'organisateur ou un gestionnaire du périmètre. Date de réalisation ni dans le futur
    /// ni avant la création de l'exercice, durée positive, résultat ; présence de chaque participant envoyé. À un format
    /// mesuré : le temps de reprise mesuré et la perte de données de chaque service visé, l'issue de chaque étape du plan
    /// encore dans le champ. Un exercice qui n'est pas mesuré ne porte aucune mesure (400). SCM-06 : chaque étape Faite ou
    /// En échec enregistre un test de restauration du CI, si qui enregistre la réalisation en a le droit sur ce CI.
    /// </summary>
    [HttpPost("realization")]
    public async Task<IActionResult> Realize(int id, ExerciseRealizationDto dto)
    {
        var scope = await access.GetAsync();
        var e = await db.ContinuityExercises.Include(x => x.Participants).Include(x => x.Services).ThenInclude(s => s.Service)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !scope.Sees(e.PerimeterId)) return NotFound();
        if (!scope.ManagerOn(e.PerimeterId) && !User.Designates(e.OwnerType, e.OwnerId)) return Forbid();
        IActionResult Refuse(string message) => BadRequest(new { message });
        if (e.Status != "Préparé") return Refuse($"La réalisation s'enregistre sur un exercice Préparé : celui-ci est « {e.Status} ».");

        if (dto.PerformedOn is not { } performed) return Refuse("Donner la date de réalisation.");
        var day = DateTime.SpecifyKind(performed.Date, DateTimeKind.Utc);
        if (day > clock.Today) return Refuse("La date de réalisation ne peut pas être dans le futur.");
        if (day < OrganisationClock.TodayIn(clock.Zone, e.CreatedAt)) return Refuse("La date de réalisation ne peut pas précéder la création de l'exercice.");
        if (dto.DurationHours is not > 0 || dto.DurationHours > 99999) return Refuse("Donner la durée de l'exercice, en heures : un nombre positif.");
        if (Allowed.Check("Résultat", dto.Result, ContinuityExercise.Results) is { } badResult) return Refuse(badResult);

        var steps = await db.ExerciseSteps.Where(s => s.ExerciseId == id).ToListAsync();
        var measures = dto.Services ?? [];
        var outcomes = dto.Steps ?? [];
        if (!e.Measured)
        {
            // Rien n'est exécuté : aucune mesure n'a de sens.
            if (measures.Count > 0 || outcomes.Count > 0)
                return Refuse("Un exercice qui n'est pas une Reprise à un format mesuré ne porte ni temps de reprise ni issue d'étape : rien n'y est exécuté.");
        }
        else
        {
            if (measures.GroupBy(m => m.ServiceId).Any(g => g.Count() > 1) || outcomes.GroupBy(o => o.StepId).Any(g => g.Count() > 1))
                return Refuse("Un service ou une étape ne se mesure qu'une fois.");
            if (measures.FirstOrDefault(m => e.Services.All(s => s.ServiceId != m.ServiceId)) is not null) return Refuse("Une mesure porte sur un service que l'exercice ne vise pas.");
            if (outcomes.FirstOrDefault(o => steps.All(s => s.Id != o.StepId)) is not null) return Refuse("Une issue porte sur une étape qui n'est pas au plan.");
            foreach (var s in e.Services)
            {
                var m = measures.FirstOrDefault(x => x.ServiceId == s.ServiceId);
                if (m is null || m.RecoveryHours is not >= 0 || m.DataLossHours is not >= 0 || m.RecoveryHours > 99999 || m.DataLossHours > 99999)
                    return Refuse($"Donner le temps de reprise mesuré et la perte de données constatée du service {s.Service!.Reference}, en heures.");
            }
            foreach (var s in ExercisePlan.InOrder(steps))
            {
                var o = outcomes.FirstOrDefault(x => x.StepId == s.Id);
                // Une étape déjà écartée du champ le reste, sans avoir à le redire.
                if (o is null && s.Status == ExerciseStep.Excluded) continue;
                if (o is null || !Outcomes.Contains(o.Outcome))
                    return Refuse($"Donner l'issue de l'étape « {ExercisePlan.View(s, scope).Title} » : Faite, En échec ou Sans objet.");
            }
        }
        var known = e.Participants.ToDictionary(p => $"{p.PrincipalType}:{p.PrincipalId.ToLowerInvariant()}");
        foreach (var p in dto.Presences ?? [])
            if (!known.ContainsKey($"{p.PrincipalType}:{p.PrincipalId?.Trim().ToLowerInvariant()}"))
                return Refuse("Une présence porte sur quelqu'un qui n'est pas participant de l'exercice.");

        (e.PerformedOn, e.DurationHours, e.Result) = (day, Math.Round(dto.DurationHours!.Value, 1), dto.Result);
        foreach (var p in dto.Presences ?? []) known[$"{p.PrincipalType}:{p.PrincipalId!.Trim().ToLowerInvariant()}"].Present = p.Present;
        foreach (var m in measures)
        {
            var s = e.Services.First(x => x.ServiceId == m.ServiceId);
            (s.RecoveryHours, s.DataLossHours) = (Math.Round(m.RecoveryHours!.Value, 1), Math.Round(m.DataLossHours!.Value, 1));
        }
        foreach (var o in outcomes) steps.First(s => s.Id == o.StepId).Status = o.Outcome!;
        await RecordTestsAsync(e, steps, day, scope);
        (e.Status, e.UpdatedAt) = ("Réalisé", DateTime.UtcNow);
        await db.SaveChangesAsync();

        return Ok(new { Exercise = ContinuityExerciseView.From(e), Steps = ExercisePlan.InOrder(steps).Select(s => ExercisePlan.View(s, scope)) });
    }

    /// <summary>
    /// SCM-06 : un test de restauration par étape Faite (Réussi) ou En échec (Échoué) qui porte un CI, daté de la
    /// réalisation, qui cite l'exercice ; l'exercice est relié au CI. Le droit est celui de CAR-17 : propriétaire du CI ou
    /// gestionnaire de son périmètre ; sans lui, l'étape le dit (« test non enregistré »).
    /// </summary>
    private async Task RecordTestsAsync(ContinuityExercise e, List<ExerciseStep> steps, DateTime day, PerimeterScope scope)
    {
        var tested = steps.Where(s => s.ConfigurationItemId is not null && s.Status is "Faite" or "En échec").ToList();
        var ids = tested.Select(s => s.ConfigurationItemId!.Value).ToList();
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.PerimeterId, c.OwnerType, c.OwnerId }).ToDictionaryAsync(c => c.Id);
        var linked = (await db.ItemLinks.Where(l => l.FromType == "exercise" && l.FromId == e.Id && l.ToType == "ci").Select(l => l.ToId).ToListAsync()).ToHashSet();
        foreach (var step in tested)
        {
            var ci = cis[step.ConfigurationItemId!.Value];
            step.TestRecorded = scope.ManagerOn(ci.PerimeterId) || User.Designates(ci.OwnerType, ci.OwnerId);
            if (step.TestRecorded != true) continue;
            db.RestorationTests.Add(new RestorationTest
            {
                ConfigurationItemId = ci.Id, TestedOn = day, Result = step.Status == "Faite" ? "Réussi" : "Échoué",
                Comment = $"Exercice {e.Reference} : {e.Title}", RecordedBy = Me, RecordedByDisplayName = MyDisplay,
            });
            if (linked.Add(ci.Id)) db.ItemLinks.Add(new ItemLink { FromType = "exercise", FromId = e.Id, ToType = "ci", ToId = ci.Id, CreatedBy = Me });
        }
    }
}
