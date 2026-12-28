using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Organisation;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Conduite en direct d'une opération (F20, étapes 4a à 4c : SCM-13, SCM-15, journal de SCM-18, tableau de conduite de SCM-25) : le départ, chaque geste sur une étape, le journal.
/// Chaque geste est une requête à part, qui n'écrit que son étape : deux intervenants ne s'écrasent pas.
/// </summary>
[ApiController]
[Route("api/continuity-exercises/{id:int}")]
[Authorize(Policy = "User")]
public class ExerciseConductController(AppDbContext db, PerimeterAccess access, OrganisationClock clock, Notifier notify) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;
    private IActionResult Refuse(string message) => BadRequest(new { message });

    private async Task<(ContinuityExercise? Exercise, PerimeterScope Scope, bool Leads)> FindAsync(int id)
    {
        var scope = await access.GetAsync();
        var e = await db.ContinuityExercises.Include(x => x.Participants).FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !scope.Sees(e.PerimeterId)) return (null, scope, false);
        return (e, scope, scope.ManagerOn(e.PerimeterId) || User.Designates(e.OwnerType, e.OwnerId));
    }

    /// <summary>Entrée que Tafarina inscrit de lui-même au journal (SCM-15), signée de qui a fait le geste.</summary>
    private void Log(int exerciseId, DateTime at, string kind, string text) => db.ExerciseLogEntries.Add(new ExerciseLogEntry
    {
        ExerciseId = exerciseId, At = at, Kind = kind, Text = text.Length > 2000 ? text[..2000] : text, Author = Me, AuthorDisplayName = MyDisplay, Automatic = true,
    });

    /// <summary>
    /// SCM-13 : « Démarrer » — Préparé → En cours, par l'organisateur ou un gestionnaire du périmètre. L'instant de départ,
    /// T0, est fixé ; le plan est figé. Une Crise ou un exercice Sur table se conduit sans plan : un départ, un journal, une fin.
    /// </summary>
    [HttpPost("start")]
    public async Task<IActionResult> Start(int id)
    {
        var (e, _, leads) = await FindAsync(id);
        if (e is null) return NotFound();
        if (!leads) return Forbid();
        if (e.Status != "Préparé") return Refuse($"Une opération se démarre sur un exercice Préparé : celui-ci est « {e.Status} ».");
        var now = clock.UtcNow;
        (e.Status, e.StartedAt, e.UpdatedAt) = ("En cours", now, now);
        Log(id, now, "Fait marquant", "Départ de l'opération.");
        await db.SaveChangesAsync();
        // SCM-23 : départ d'une opération → participants.
        ExerciseNotifications.Participants(notify, e, "Opération démarrée");
        await notify.SaveAsync();
        return Ok(new { e.Id, e.Status, e.StartedAt });
    }

    /// <summary>
    /// L'étape d'une opération En cours, pour qui peut agir sur elle : son intervenant, l'organisateur, un gestionnaire du
    /// périmètre de l'exercice (403 sinon).
    /// </summary>
    private async Task<(ContinuityExercise? Exercise, ExerciseStep? Step, PerimeterScope Scope, IActionResult? Refusal)> StepAsync(int id, int stepId)
    {
        var (e, scope, leads) = await FindAsync(id);
        if (e is null) return (null, null, scope, NotFound());
        var step = await db.ExerciseSteps.FirstOrDefaultAsync(s => s.Id == stepId && s.ExerciseId == id);
        if (step is null) return (e, null, scope, NotFound());
        if (!leads && !(step.AssigneeId is { } who && User.Designates("User", who))) return (e, step, scope, Forbid());
        if (e.Status != "En cours") return (e, step, scope, Refuse($"Les étapes se traitent pendant l'opération : l'exercice est « {e.Status} »."));
        return (e, step, scope, null);
    }

    private async Task<IActionResult> StepViewAsync(ExerciseStep step, PerimeterScope scope) =>
        Ok(ExercisePlan.View(step, scope, await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == step.ExerciseId).ToListAsync()));

    /// <summary>
    /// SCM-13 : une étape À faire passe En cours ; En échec, elle se reprend, et la tentative est comptée. Lancée avant que ses
    /// prérequis soient Faits, elle est acceptée, signalée, et le journal le note.
    /// </summary>
    [HttpPost("steps/{stepId:int}/start")]
    public async Task<IActionResult> StartStep(int id, int stepId)
    {
        var (e, step, scope, refusal) = await StepAsync(id, stepId);
        if (refusal is not null) return refusal;
        if (step!.Status is not (ExerciseStep.Todo or "En échec")) return Refuse($"Une étape se lance quand elle est À faire, ou se reprend quand elle est En échec : celle-ci est « {step.Status} ».");
        var now = clock.UtcNow;
        var others = await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == id && s.Id != stepId).ToListAsync();
        var pending = ExercisePlan.Prerequisites(step, others).Where(p => p.Status is not ("Faite" or ExerciseStep.Excluded)).ToList();
        (step.Status, step.StartedAt, step.EndedAt, step.Attempts) = ("En cours", step.StartedAt ?? now, null, step.Attempts + 1);
        step.BeforePrerequisites = pending.Count > 0;
        if (pending.Count > 0)
            Log(id, now, "Fait marquant", $"Étape lancée avant ses prérequis : {ExerciseNotifications.StepName(e!, step)} (reste : {string.Join(", ", pending.Select(p => ExerciseNotifications.StepName(e!, p)))}).");
        e!.UpdatedAt = now;
        await db.SaveChangesAsync();
        return await StepViewAsync(step, scope);
    }

    /// <summary>SCM-13 : une étape En cours est Faite ; Tafarina note l'instant et qui l'a terminée.</summary>
    [HttpPost("steps/{stepId:int}/finish")]
    public async Task<IActionResult> FinishStep(int id, int stepId) => await EndStepAsync(id, stepId, "Faite");

    /// <summary>SCM-13 : une étape En cours est En échec ; le journal le note, et elle se signale sur celles qui en dépendent.</summary>
    [HttpPost("steps/{stepId:int}/fail")]
    public async Task<IActionResult> FailStep(int id, int stepId) => await EndStepAsync(id, stepId, "En échec");

    private async Task<IActionResult> EndStepAsync(int id, int stepId, string status)
    {
        var (e, step, scope, refusal) = await StepAsync(id, stepId);
        if (refusal is not null) return refusal;
        if (step!.Status != "En cours") return Refuse($"Seule une étape En cours se termine : celle-ci est « {step.Status} ».");
        var now = clock.UtcNow;
        (step.Status, step.EndedAt, step.FinishedBy) = (status, now, Me);
        if (status == "En échec") Log(id, now, "Difficulté", $"Étape en échec : {ExerciseNotifications.StepName(e!, step)}.");
        e!.UpdatedAt = now;
        await db.SaveChangesAsync();
        // SCM-23 : étape En échec → organisateur et gestionnaires du périmètre ; dernière étape de la carte d'un service
        // Faite, reprise à prononcer → responsable du service et gestionnaires de son périmètre.
        if (status == "En échec") ExerciseNotifications.Leads(notify, e, $"Étape en échec : {ExerciseNotifications.StepName(e, step)}");
        else if (e.Measured && step.ServiceIds.Length > 0)
        {
            var all = await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == id).ToListAsync();
            var aimed = await db.ExerciseServices.AsNoTracking().Include(s => s.Service)
                .Where(s => s.ExerciseId == id && step.ServiceIds.Contains(s.ServiceId) && s.RecoveredAt == null && !s.NotRecovered).ToListAsync();
            foreach (var s in aimed.Where(s => all.Where(x => x.ServiceIds.Contains(s.ServiceId)).All(x => x.Status is "Faite" or ExerciseStep.Excluded)))
                ExerciseNotifications.Service(notify, s.Service!, $"Service remis en état, reprise à prononcer ({e.Reference})");
        }
        await notify.SaveAsync();
        return await StepViewAsync(step, scope);
    }

    /// <summary>
    /// SCM-25 : le tableau de conduite — avancement par vague, étapes prêtes, en cours, en retard et en échec, reprise
    /// projetée et état de chaque service visé, courbe de rétablissement, dernières entrées du journal. Il se lit de qui voit
    /// l'exercice, à tout moment : avant le départ et après la fin, il dit où en est le plan.
    /// </summary>
    [HttpGet("conduct")]
    public async Task<IActionResult> Conduct(int id)
    {
        var scope = await access.GetAsync();
        var e = await db.ContinuityExercises.AsNoTracking().Include(x => x.Services).ThenInclude(s => s.Service).FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !scope.Sees(e.PerimeterId)) return NotFound();
        var steps = await db.ExerciseSteps.AsNoTracking().Where(s => s.ExerciseId == id).ToListAsync();
        // Une opération terminée se lit à l'instant de sa fin : rien n'y court plus.
        var table = ExerciseConductTable.Of(e, steps, e.EndedAt ?? clock.UtcNow, scope);
        var log = await db.ExerciseLogEntries.AsNoTracking().Where(l => l.ExerciseId == id).OrderByDescending(l => l.At).ThenByDescending(l => l.Id).Take(10).ToListAsync();
        // SCM-14, SCM-27 (#829) : à quatre yeux, l'organisateur l'apprend avant de saisir une reprise qu'on lui refuserait.
        var barred = User.Designates(e.OwnerType, e.OwnerId) && (await ContinuitySettings.ReadAsync(db)).FourEyes;
        return Ok(new
        {
            Exercise = new { e.Id, e.Reference, e.Title, e.Status, e.Format, e.StartedAt, e.EndedAt, e.Measured, e.IncidentId, OrganizerBarredFromRecovery = barred },
            Table = table, Log = log.Select(ExerciseLogEntryView.From),
        });
    }

    /// <summary>SCM-15 : le journal de l'opération, du plus ancien au plus récent ; il se lit de qui voit l'exercice.</summary>
    [HttpGet("log")]
    public async Task<IActionResult> GetLog(int id)
    {
        var (e, _, _) = await FindAsync(id);
        if (e is null) return NotFound();
        return Ok((await db.ExerciseLogEntries.AsNoTracking().Where(l => l.ExerciseId == id).OrderBy(l => l.At).ThenBy(l => l.Id).ToListAsync())
            .Select(ExerciseLogEntryView.From));
    }

    /// <summary>
    /// SCM-15 : une entrée au journal, écrite par l'organisateur, un participant ou un gestionnaire du périmètre, une fois
    /// l'opération démarrée et tant que l'exercice n'est pas Clos. Une entrée ne se modifie ni ne se retire : une correction
    /// est une nouvelle entrée. SCM-18 : l'organisateur ou un gestionnaire date une entrée après coup (<c>At</c>), entre T0 et
    /// maintenant ; elle est marquée telle. SCM-51 : avec l'en-tête <c>X-Tafarina-Proposal</c>, l'entrée accepte un point de
    /// situation préparé par la rédaction assistée — de nature « Point de situation », signée de qui l'accepte, le journal
    /// d'audit en garde l'origine ; texte gardé tel quel : acceptée ; modifié : corrigée.
    /// </summary>
    [HttpPost("log")]
    public async Task<IActionResult> AddLog(int id, ExerciseLogEntryDto dto, [FromServices] IFeatureGate gate)
    {
        var (e, _, leads) = await FindAsync(id);
        if (e is null) return NotFound();
        Proposal? proposal = null;
        if (Request.Headers.TryGetValue(ProposalDecisions.Header, out var header))
        {
            if (!int.TryParse(header, out var proposalId)) return Refuse("Proposition invalide.");
            proposal = await db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId && p.TargetType == "exercise" && p.TargetId == id
                && p.Field == ExerciseDrafts.SituationField && p.Status == Proposal.Open);
            // RED-09 : un brouillon n'existe que pour son demandeur.
            if (proposal is null || !await gate.IsEnabledAsync(proposal.Feature) || !ProposalDecisions.SeenBy(proposal, Me))
                return NotFound(new { message = "Proposition introuvable ou déjà décidée." });
            if (dto.Kind != ExerciseDrafts.SituationKind)
                return Refuse($"Un point de situation préparé par la rédaction assistée s'inscrit sous la nature « {ExerciseDrafts.SituationKind} ».");
        }
        if (!leads && !e.Participants.Any(p => User.Designates(p.PrincipalType, p.PrincipalId))) return Forbid();
        if (e.Status is not ("En cours" or "Réalisé")) return Refuse($"Le journal s'écrit une fois l'opération démarrée et jusqu'à la clôture : l'exercice est « {e.Status} ».");
        if (Allowed.Check("Nature", dto.Kind, ExerciseLogEntry.Kinds) is { } bad) return Refuse(bad);
        if (string.IsNullOrWhiteSpace(dto.Text)) return Refuse("Écrire l'entrée du journal.");
        if (dto.Text.Trim().Length > 2000) return Refuse("Une entrée du journal tient en 2 000 caractères.");
        var at = clock.UtcNow;
        if (dto.At is { } given)
        {
            if (!leads) return Forbid();
            var asked = Dates.Utc(given)!.Value;
            if (asked < e.StartedAt || asked > at.AddMinutes(1)) return Refuse("Une entrée saisie après coup se date entre le départ de l'opération (T0) et maintenant.");
            at = asked;
        }
        var entry = new ExerciseLogEntry
        {
            ExerciseId = id, At = at, Kind = dto.Kind!, Text = dto.Text.Trim(), Author = Me, AuthorDisplayName = MyDisplay, EnteredAfterwards = dto.At is not null,
        };
        db.ExerciseLogEntries.Add(entry);
        if (proposal is not null)
            // RED-10, OPT-08 : l'origine au journal d'audit de l'exercice.
            db.AuditEntries.Add(new AuditEntry
            {
                EntityType = "exercise", EntityId = e.Id, Reference = e.Reference, Action = AuditEntry.Modification, Field = "journal de l'opération",
                NewValue = ExerciseDrafts.SituationKind, Author = Me, AuthorDisplayName = MyDisplay, At = at, Origin = AuditEntry.AssistedDrafting,
            });
        await db.SaveChangesAsync();
        if (proposal is not null)
            await ProposalDecisions.DecideAsync(db, proposal, entry.Text == proposal.After ? Proposal.Accepted : Proposal.Corrected, entry.Text, MyDisplay);
        return Ok(ExerciseLogEntryView.From(entry));
    }
}
