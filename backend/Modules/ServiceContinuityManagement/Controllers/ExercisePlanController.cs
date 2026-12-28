using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Plan d'exécution d'une Reprise mesurée (F20, étape 2b : SCM-12, champ de SCM-03). Il se lit de qui voit l'exercice ; il
/// se dresse et se retouche par l'organisateur ou un gestionnaire du périmètre, tant que l'exercice est Planifié ou Préparé.
/// </summary>
[ApiController]
[Route("api/continuity-exercises/{id:int}")]
[Authorize(Policy = "User")]
public class ExercisePlanController(AppDbContext db, PerimeterAccess access, Notifier notify) : ControllerBase
{
    private async Task<(ContinuityExercise? Exercise, PerimeterScope Scope)> FindAsync(int id)
    {
        var scope = await access.GetAsync();
        var e = await db.ContinuityExercises.FirstOrDefaultAsync(x => x.Id == id);
        // Hors de ses périmètres, l'exercice n'existe pas pour l'utilisateur (PER-05).
        return (e is not null && scope.Sees(e.PerimeterId) ? e : null, scope);
    }

    /// <summary>
    /// Le plan se retouche par l'organisateur ou un gestionnaire du périmètre (403), avant le démarrage (400). En cours
    /// d'opération (<paramref name="running"/>), seuls restent permis l'ajout d'une étape et la désignation d'un intervenant (SCM-13).
    /// </summary>
    private IActionResult? Refusal(ContinuityExercise e, PerimeterScope scope, bool running = false)
    {
        if (!scope.ManagerOn(e.PerimeterId) && !User.Designates(e.OwnerType, e.OwnerId)) return Forbid();
        if (!e.Measured) return BadRequest(new { message = "Seule une Reprise à un format mesuré (Simulation, Grandeur réelle) a un plan d'exécution." });
        if (running && e.Status == "En cours") return null;
        if (e.Status is not ("Planifié" or "Préparé")) return BadRequest(new { message = "Le plan d'exécution est figé au démarrage : il ne se retouche plus." });
        return null;
    }

    private async Task<List<ExerciseStep>> StepsAsync(int id) =>
        ExercisePlan.InOrder(await db.ExerciseSteps.Where(s => s.ExerciseId == id).ToListAsync()).ToList();

    private async Task<IActionResult> PlanAsync(ContinuityExercise e, PerimeterScope scope)
    {
        var steps = await StepsAsync(e.Id);
        return Ok(new
        {
            e.Id, e.Reference, Measured = e.Measured, Editable = e.Measured && e.Status is "Planifié" or "Préparé",
            Waves = steps.Select(s => s.Wave).Distinct().Count(), Steps = steps.Select(s => ExercisePlan.View(s, scope, steps)),
        });
    }

    /// <summary>SCM-12 : le plan, étape par étape ; <c>?format=csv</c> : la feuille de conduite, à imprimer.</summary>
    [HttpGet("plan")]
    public async Task<IActionResult> Get(int id, [FromQuery] string? format)
    {
        var (e, scope) = await FindAsync(id);
        if (e is null) return NotFound();
        if (format != "csv") return await PlanAsync(e, scope);

        var csv = new StringBuilder().Line("Feuille de conduite", CsvExport.Cell(e.Reference), CsvExport.Cell(e.Title))
            .Line("Vague", "Étape", "Durée prévue (heures)", "Procédure", "Site de secours", "Intervenant", "Statut", "Motif");
        foreach (var s in (await StepsAsync(id)).Select(s => ExercisePlan.View(s, scope)))
            csv.Line(s.Wave.ToString(CultureInfo.InvariantCulture) + (s.InCycle ? " (cycle)" : ""), CsvExport.Cell(s.Title),
                s.PlannedHours?.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) ?? "", CsvExport.Cell(s.ProcedureTitle), CsvExport.Cell(s.RecoverySite),
                CsvExport.Cell(s.AssigneeDisplayName), CsvExport.Cell(s.Status), CsvExport.Cell(s.ExclusionReason));
        return File(CsvExport.Bytes(csv), CsvExport.ContentType, $"tafarina-feuille-de-conduite-{e.Reference}.csv");
    }

    /// <summary>SCM-12 : dresse le plan depuis les cartes des services visés, ou le redresse après un changement de la CMDB.</summary>
    [HttpPost("plan")]
    public async Task<IActionResult> Dress(int id)
    {
        var (e, scope) = await FindAsync(id);
        if (e is null) return NotFound();
        if (Refusal(e, scope) is { } refusal) return refusal;
        var services = await db.ExerciseServices.Where(s => s.ExerciseId == id).Select(s => s.ServiceId).ToListAsync();
        await ExercisePlan.DressAsync(db, id, services);
        e.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await PlanAsync(e, scope);
    }

    private static string? CheckFree(string? title, int? wave, decimal? hours) =>
        string.IsNullOrWhiteSpace(title) ? "Nommer l'action."
        : title.Trim().Length > 250 ? "Le nom de l'action dépasse 250 caractères."
        : wave is < 1 or > 999 ? "La vague d'une action va de 1 à 999."
        : hours is < 0 or > 99999 ? "La durée prévue d'une action est positive."
        : null;

    /// <summary>
    /// SCM-12 : action libre ajoutée au plan, dans une vague, après les étapes des CI. SCM-13 : en cours d'opération, l'étape
    /// est marquée « ajoutée en cours d'opération » ; avec un CI absent du plan (<c>ConfigurationItemId</c>), c'est une
    /// dépendance découverte, nommée d'après lui.
    /// </summary>
    [HttpPost("steps")]
    public async Task<IActionResult> AddStep(int id, ExerciseStepDto dto)
    {
        var (e, scope) = await FindAsync(id);
        if (e is null) return NotFound();
        if (Refusal(e, scope, running: true) is { } refusal) return refusal;
        var running = e.Status == "En cours";
        var title = dto.Title;
        (int Id, int PerimeterId)? discovered = null;
        if (dto.ConfigurationItemId is { } ciId)
        {
            if (!running) return BadRequest(new { message = "Un CI étranger aux cartes des services visés ne s'ajoute qu'en cours d'opération : avant, le plan se dresse depuis la cartographie." });
            var ci = await db.ConfigurationItems.AsNoTracking().Where(c => c.Id == ciId).Select(c => new { c.Id, c.PerimeterId, c.Reference, c.Title }).FirstOrDefaultAsync();
            if (ci is null || !scope.Sees(ci.PerimeterId)) return BadRequest(new { message = "Ce CI n'existe pas, ou vous ne le voyez pas." });
            if (await db.ExerciseSteps.AnyAsync(s => s.ExerciseId == id && s.ConfigurationItemId == ciId)) return Conflict(new { message = "Ce CI a déjà son étape au plan." });
            (title, discovered) = ($"{ci.Reference} {ci.Title}", (ci.Id, ci.PerimeterId));
        }
        if (CheckFree(title, dto.Wave ?? 1, dto.PlannedHours) is { } error) return BadRequest(new { message = error });
        var step = new ExerciseStep
        {
            ExerciseId = id, Title = title!.Trim(), Wave = dto.Wave ?? 1, Position = ExerciseStep.FreePosition,
            PlannedHours = dto.PlannedHours is { } h ? Math.Round(h, 1) : null, AddedDuringOperation = running,
            ConfigurationItemId = discovered?.Id, CiPerimeterId = discovered?.PerimeterId,
        };
        Assign(step, dto.AssigneeId, dto.AssigneeDisplayName);
        if (Lengths.Check(step) is { } tooLong) return BadRequest(new { message = tooLong });
        db.ExerciseSteps.Add(step);
        e.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await EntrustedAsync(e, step, null);
        return Ok(ExercisePlan.View(step, scope));
    }

    private static void Assign(ExerciseStep step, string? id, string? display)
    {
        var who = string.IsNullOrWhiteSpace(id) ? null : id.Trim();
        (step.AssigneeId, step.AssigneeDisplayName) = (who, who is null ? null : string.IsNullOrWhiteSpace(display) ? who : display.Trim());
    }

    /// <summary>
    /// SCM-12 : désigne l'intervenant d'une étape, l'écarte du champ (Sans objet, avec un motif) ou l'y remet ; d'une action
    /// libre, change aussi le nom, la vague et la durée prévue.
    /// </summary>
    [HttpPut("steps/{stepId:int}")]
    public async Task<IActionResult> UpdateStep(int id, int stepId, ExerciseStepUpdateDto dto)
    {
        var (e, scope) = await FindAsync(id);
        if (e is null) return NotFound();
        if (Refusal(e, scope, running: true) is { } refusal) return refusal;
        var step = await db.ExerciseSteps.FirstOrDefaultAsync(s => s.Id == stepId && s.ExerciseId == id);
        if (step is null) return NotFound();
        // En cours d'opération, seul l'intervenant d'une étape se désigne encore.
        if (e.Status == "En cours" && (dto.Excluded is not null || dto.Title is not null || dto.Wave is not null || dto.PlannedHours is not null))
            return BadRequest(new { message = "Le plan d'exécution est figé au démarrage : seul l'intervenant d'une étape se désigne encore." });

        var before = step.AssigneeId;
        if (dto.AssigneeId is not null) Assign(step, dto.AssigneeId, dto.AssigneeDisplayName);
        if (dto.Excluded == true)
        {
            if (string.IsNullOrWhiteSpace(dto.ExclusionReason)) return BadRequest(new { message = "Donner le motif qui écarte l'étape du champ." });
            (step.Status, step.ExclusionReason) = (ExerciseStep.Excluded, dto.ExclusionReason.Trim());
        }
        else if (dto.Excluded == false) (step.Status, step.ExclusionReason) = (ExerciseStep.Todo, null);
        if (dto.Title is not null || dto.Wave is not null || dto.PlannedHours is not null)
        {
            if (step.CiPerimeterId is not null)
                return BadRequest(new { message = "Le nom, la vague et la durée prévue d'une étape de CI viennent de la cartographie : seule une action libre se retouche." });
            if (CheckFree(dto.Title ?? step.Title, dto.Wave ?? step.Wave, dto.PlannedHours ?? step.PlannedHours) is { } error)
                return BadRequest(new { message = error });
            (step.Title, step.Wave) = ((dto.Title ?? step.Title).Trim(), dto.Wave ?? step.Wave);
            if (dto.PlannedHours is { } h) step.PlannedHours = Math.Round(h, 1);
        }
        if (Lengths.Check(step) is { } tooLong) return BadRequest(new { message = tooLong });
        e.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await EntrustedAsync(e, step, before);
        return Ok(ExercisePlan.View(step, scope));
    }

    /// <summary>SCM-23 : étape confiée → son intervenant, quand il change ; qui se désigne lui-même n'est pas notifié.</summary>
    private async Task EntrustedAsync(ContinuityExercise e, ExerciseStep step, string? before)
    {
        if (step.AssigneeId is null || string.Equals(step.AssigneeId, before, StringComparison.OrdinalIgnoreCase)) return;
        // Le titre d'une étape de CI porte sa référence et son nom : masqués hors du périmètre de l'exercice, comme l'écran du plan (CAR-08).
        var name = ExerciseNotifications.StepName(e, step);
        notify.ToUser(e, "exercise", step.AssigneeId, $"Étape confiée : {(name.Length > 180 ? name[..180] : name)}");
        await notify.SaveAsync();
    }

    /// <summary>SCM-12 : retire une action libre ; une étape de CI s'écarte du champ, elle ne se retire pas.</summary>
    [HttpDelete("steps/{stepId:int}")]
    public async Task<IActionResult> RemoveStep(int id, int stepId)
    {
        var (e, scope) = await FindAsync(id);
        if (e is null) return NotFound();
        if (Refusal(e, scope) is { } refusal) return refusal;
        var step = await db.ExerciseSteps.FirstOrDefaultAsync(s => s.Id == stepId && s.ExerciseId == id);
        if (step is null) return NotFound();
        if (step.CiPerimeterId is not null)
            return BadRequest(new { message = "Une étape de CI ne se retire pas : elle s'écarte du champ, avec un motif." });
        db.ExerciseSteps.Remove(step);
        e.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
