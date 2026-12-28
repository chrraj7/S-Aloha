using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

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
    /// ni avant la création de l'exercice, durée positive, résultat ; présence de chaque participant, exigée. À un format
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
        // SCM-04 : la présence de chaque participant est exigée (décision du mainteneur du 2026-12-22).
        var given = (dto.Presences ?? []).Select(p => $"{p.PrincipalType}:{p.PrincipalId!.Trim().ToLowerInvariant()}").ToHashSet();
        if (ExerciseOperationController.MissingPresence(e.Participants, given, "enregistrer la réalisation") is { } missing) return Refuse(missing);

        (e.PerformedOn, e.DurationHours, e.Result) = (day, Math.Round(dto.DurationHours!.Value, 1), dto.Result);
        foreach (var p in dto.Presences ?? []) known[$"{p.PrincipalType}:{p.PrincipalId!.Trim().ToLowerInvariant()}"].Present = p.Present;
        foreach (var m in measures)
        {
            var s = e.Services.First(x => x.ServiceId == m.ServiceId);
            (s.RecoveryHours, s.DataLossHours) = (Math.Round(m.RecoveryHours!.Value, 1), Math.Round(m.DataLossHours!.Value, 1));
        }
        foreach (var o in outcomes) steps.First(s => s.Id == o.StepId).Status = o.Outcome!;
        // SCM-34 : sans conduite, la reprise d'un service est complète si aucune étape de sa carte n'est En échec.
        foreach (var s in e.Services) s.Partial = e.Measured && steps.Any(x => x.ServiceIds.Contains(s.ServiceId) && x.Status == "En échec");
        if (e.Measured) await ExerciseMeasures.SnapshotEstimatesAsync(db, e);
        // SCM-06 : le droit d'enregistrer un test est celui de qui enregistre la réalisation.
        await ExerciseRestorationTests.RecordAsync(db, e, steps, _ => day, (ci, _) => Task.FromResult(scope.ManagerOn(ci.PerimeterId) || User.Designates(ci.OwnerType, ci.OwnerId)), Me, MyDisplay);
        (e.Status, e.UpdatedAt) = ("Réalisé", DateTime.UtcNow);
        await db.SaveChangesAsync();

        return Ok(new { Exercise = ContinuityExerciseView.From(e), Steps = ExercisePlan.InOrder(steps).Select(s => ExercisePlan.View(s, scope)) });
    }

    /// <summary>
    /// SCM-04 : une présence notée à la réalisation ne se corrige plus, sauf par l'Admin (décision du mainteneur du
    /// 2026-12-22) : sur un exercice Réalisé, avant sa clôture, avec un motif. Chaque présence changée laisse une ligne au
    /// journal d'audit de l'exercice, motif compris.
    /// </summary>
    [HttpPut("presences")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> CorrectPresences(int id, PresenceCorrectionDto dto)
    {
        var e = await db.ContinuityExercises.Include(x => x.Participants).Include(x => x.Services).ThenInclude(s => s.Service)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return NotFound();
        IActionResult Refuse(string message) => BadRequest(new { message });
        if (e.Status != "Réalisé") return Refuse($"Une présence se corrige sur un exercice Réalisé, avant sa clôture : celui-ci est « {e.Status} ».");
        var reason = dto.Reason?.Trim() ?? "";
        if (reason.Length == 0) return Refuse("Donner le motif de la correction.");
        if (reason.Length > 500) return Refuse("Le motif dépasse 500 caractères.");
        if (dto.Presences is not { Count: > 0 } presences) return Refuse("Donner au moins une présence à corriger.");
        var known = e.Participants.ToDictionary(p => $"{p.PrincipalType}:{p.PrincipalId.ToLowerInvariant()}");
        if (presences.Any(p => !known.ContainsKey($"{p.PrincipalType}:{p.PrincipalId?.Trim().ToLowerInvariant()}")))
            return Refuse("Une présence porte sur quelqu'un qui n'est pas participant de l'exercice.");

        static string Said(bool? present) => present switch { true => "Présent", false => "Absent", _ => "Non notée" };
        var now = DateTime.UtcNow;
        var changed = 0;
        foreach (var p in presences)
        {
            var participant = known[$"{p.PrincipalType}:{p.PrincipalId!.Trim().ToLowerInvariant()}"];
            if (participant.Present == p.Present) continue;
            var field = $"présence de {participant.PrincipalDisplayName}";
            db.AuditEntries.Add(new Core.Audit.AuditEntry
            {
                EntityType = "exercise", EntityId = e.Id, Reference = e.Reference, Action = Core.Audit.AuditEntry.Modification,
                Field = field.Length > 100 ? field[..100] : field, OldValue = Said(participant.Present), NewValue = Said(p.Present), Reason = reason,
                Author = Me, AuthorDisplayName = MyDisplay, At = now,
            });
            participant.Present = p.Present;
            changed++;
        }
        if (changed == 0) return Refuse("Aucune présence ne change.");
        e.UpdatedAt = now;
        await db.SaveChangesAsync();
        return Ok(ContinuityExerciseView.From(e));
    }
}
