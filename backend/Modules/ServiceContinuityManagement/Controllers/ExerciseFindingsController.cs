using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Notifications;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.ContinualImprovement;

namespace Tafarina.Api.Modules.ServiceContinuityManagement;

/// <summary>
/// Constats d'un exercice, leurs suites et la clôture (F20, étape 2d : SCM-07, SCM-08, constats de SCM-04). Un constat
/// s'ajoute par un participant, l'organisateur ou un gestionnaire du périmètre ; sa suite se décide par l'organisateur ou
/// un gestionnaire. Tout se fige à la clôture.
/// </summary>
[ApiController]
[Route("api/continuity-exercises/{id:int}")]
[Authorize(Policy = "User")]
public class ExerciseFindingsController(AppDbContext db, PerimeterAccess access, Notifier notify) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;
    private IActionResult Refuse(string message) => BadRequest(new { message });

    private async Task<(ContinuityExercise? Exercise, bool Leads)> FindAsync(int id)
    {
        var scope = await access.GetAsync();
        var e = await db.ContinuityExercises.Include(x => x.Participants).Include(x => x.Services).ThenInclude(s => s.Service)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !scope.Sees(e.PerimeterId)) return (null, false);
        return (e, scope.ManagerOn(e.PerimeterId) || User.Designates(e.OwnerType, e.OwnerId));
    }

    /// <summary>Tout se fige à la clôture ; un exercice annulé n'a plus de suite.</summary>
    private IActionResult? Frozen(ContinuityExercise e) =>
        e.Status is "Clos" or "Annulé" ? Refuse($"L'exercice est {e.Status.ToLowerInvariant()} : ses constats ne changent plus.") : null;

    [HttpGet("findings")]
    public async Task<IActionResult> List(int id)
    {
        var (e, _) = await FindAsync(id);
        if (e is null) return NotFound();
        return Ok((await db.ExerciseFindings.AsNoTracking().Where(f => f.ExerciseId == id).OrderBy(f => f.Id).ToListAsync()).Select(ExerciseFindingView.From));
    }

    private static string? Check(string? text, string? severity) =>
        string.IsNullOrWhiteSpace(text) ? "Décrire le constat."
        : text.Trim().Length > 500 ? "Le constat dépasse 500 caractères."
        : Allowed.Check("Gravité", severity, ExerciseFinding.Severities);

    /// <summary>SCM-04 : un participant, l'organisateur ou un gestionnaire du périmètre ajoute un constat, tant que l'exercice n'est pas Clos.</summary>
    [HttpPost("findings")]
    public async Task<IActionResult> Add(int id, ExerciseFindingDto dto)
    {
        var (e, leads) = await FindAsync(id);
        if (e is null) return NotFound();
        if (!leads && !e.Participants.Any(p => User.Designates(p.PrincipalType, p.PrincipalId))) return Forbid();
        if (Frozen(e) is { } frozen) return frozen;
        if (Check(dto.Text, dto.Severity ?? "Mineur") is { } error) return Refuse(error);
        var finding = new ExerciseFinding
        {
            ExerciseId = id, Text = dto.Text!.Trim(), Severity = dto.Severity ?? "Mineur", CreatedBy = Me, CreatedByDisplayName = MyDisplay,
        };
        db.ExerciseFindings.Add(finding);
        e.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(ExerciseFindingView.From(finding));
    }

    private async Task<(ContinuityExercise? Exercise, ExerciseFinding? Finding, IActionResult? Refusal)> LeadAsync(int id, int findingId)
    {
        var (e, leads) = await FindAsync(id);
        if (e is null) return (null, null, NotFound());
        if (!leads) return (e, null, Forbid());
        if (Frozen(e) is { } frozen) return (e, null, frozen);
        var finding = await db.ExerciseFindings.FirstOrDefaultAsync(f => f.Id == findingId && f.ExerciseId == id);
        return finding is null ? (e, null, NotFound()) : (e, finding, null);
    }

    private static void Clear(ExerciseFinding f) =>
        (f.FollowUp, f.LinkedType, f.LinkedId, f.LinkedReference, f.AcceptanceReason) = (null, null, null, null, null);

    /// <summary>
    /// SCM-07 : l'organisateur ou un gestionnaire corrige le constat et lui donne sa suite — un problème, un changement ou une
    /// amélioration existants, reliés par leur référence, ou l'acceptation d'un constat Mineur, avec un motif.
    /// </summary>
    [HttpPut("findings/{findingId:int}")]
    public async Task<IActionResult> Update(int id, int findingId, ExerciseFindingDto dto)
    {
        var (e, f, refusal) = await LeadAsync(id, findingId);
        if (refusal is not null) return refusal;
        if (Check(dto.Text ?? f!.Text, dto.Severity ?? f!.Severity) is { } error) return Refuse(error);
        (f!.Text, f.Severity) = ((dto.Text ?? f.Text).Trim(), dto.Severity ?? f.Severity);

        if (!string.IsNullOrWhiteSpace(dto.LinkedReference))
        {
            var reference = dto.LinkedReference.Trim().ToUpperInvariant();
            var kind = ItemLinks.ByReference(reference);
            var target = kind is null || !ExerciseFinding.FollowUps.ContainsKey(kind.Type) ? null
                : await kind.Query(db).FirstOrDefaultAsync(x => x.Reference == reference);
            if (target is null || !(await access.GetAsync()).Sees(target))
                return Refuse($"Aucun problème, changement ou amélioration de référence « {reference} ».");
            Clear(f);
            (f.FollowUp, f.LinkedType, f.LinkedId, f.LinkedReference) = (ExerciseFinding.FollowUps[kind!.Type], kind.Type, target.Id, target.Reference);
            await LinkAsync(e!.Id, kind.Type, target.Id);
        }
        else if (dto.Accepted == true)
        {
            // SCM-08 : un constat Majeur ne s'accepte pas.
            if (f.Severity == "Majeur") return Refuse("Un constat Majeur ne s'accepte pas : il exige une amélioration, un problème ou un changement.");
            if (string.IsNullOrWhiteSpace(dto.AcceptanceReason)) return Refuse("Donner le motif pour lequel le constat est accepté.");
            if (dto.AcceptanceReason.Trim().Length > 500) return Refuse("Le motif dépasse 500 caractères.");
            Clear(f);
            (f.FollowUp, f.AcceptanceReason) = (ExerciseFinding.Accepted, dto.AcceptanceReason.Trim());
        }
        else if (dto.Accepted == false) Clear(f);
        e!.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(ExerciseFindingView.From(f));
    }

    private async Task LinkAsync(int exerciseId, string type, int targetId)
    {
        var known = await db.ItemLinks.AnyAsync(l => (l.FromType == "exercise" && l.FromId == exerciseId && l.ToType == type && l.ToId == targetId)
                                                     || (l.ToType == "exercise" && l.ToId == exerciseId && l.FromType == type && l.FromId == targetId));
        if (!known) db.ItemLinks.Add(new ItemLink { FromType = type, FromId = targetId, ToType = "exercise", ToId = exerciseId, CreatedBy = Me });
    }

    /// <summary>
    /// SCM-07 : « Proposer une amélioration » — une amélioration Proposée au registre d'amélioration continue, source
    /// « Exercice », l'exercice relié comme origine (CSI-10), à valider par un gestionnaire.
    /// </summary>
    [HttpPost("findings/{findingId:int}/improvement")]
    public async Task<IActionResult> ProposeImprovement(int id, int findingId)
    {
        var (e, f, refusal) = await LeadAsync(id, findingId);
        if (refusal is not null) return refusal;
        if (f!.FollowUp is not null) return Conflict(new { message = "Ce constat a déjà une suite." });
        var title = $"Constat de {e!.Reference} : {f.Text}";
        var improvement = await References.CreateAsync(db, "AMI", () => new Improvement
        {
            Title = title.Length > 200 ? title[..200] : title,
            Description = $"Constat {f.Severity.ToLowerInvariant()} de l'exercice {e.Reference}, « {e.Title} » : {f.Text}",
            Status = "Proposée", Step = 2, Priority = f.Severity == "Majeur" ? "Élevée" : "Moyenne", Source = "Exercice", PerimeterId = e.PerimeterId,
            CreatedBy = Me, CreatedByDisplayName = MyDisplay,
        });
        (f.FollowUp, f.LinkedType, f.LinkedId, f.LinkedReference) = (ExerciseFinding.FollowUps["improvement"], "improvement", improvement.Id, improvement.Reference);
        db.ItemLinks.Add(new ItemLink { FromType = "improvement", FromId = improvement.Id, ToType = "exercise", ToId = e.Id, CreatedBy = Me });
        e.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        notify.ToManagers(improvement, "improvement", "Amélioration proposée");
        await notify.SaveAsync();
        return Ok(ExerciseFindingView.From(f));
    }

    /// <summary>Un constat saisi à tort se retire par l'organisateur ou un gestionnaire, avant la clôture ; l'enregistrement relié reste.</summary>
    [HttpDelete("findings/{findingId:int}")]
    public async Task<IActionResult> Remove(int id, int findingId)
    {
        var (e, f, refusal) = await LeadAsync(id, findingId);
        if (refusal is not null) return refusal;
        db.ExerciseFindings.Remove(f!);
        e!.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// SCM-08, SCM-51 : le retour d'expérience d'un exercice Réalisé, rédigé avant la clôture par l'organisateur ou un
    /// gestionnaire du périmètre ; la clôture le reprend. Avec l'en-tête <c>X-Tafarina-Proposal</c>, il accepte le brouillon
    /// de la rédaction assistée : sous le nom de qui accepte, le journal d'audit en garde l'origine ; texte gardé tel quel :
    /// acceptée ; modifié : corrigée.
    /// </summary>
    [HttpPut("feedback")]
    public async Task<IActionResult> SetFeedback(int id, ExerciseClosureDto dto, [FromServices] IFeatureGate gate)
    {
        var (e, leads) = await FindAsync(id);
        if (e is null) return NotFound();
        if (!leads) return Forbid();
        if (e.Status != "Réalisé") return Refuse($"Le retour d'expérience se rédige sur un exercice Réalisé : celui-ci est « {e.Status} ».");
        Proposal? proposal = null;
        if (Request.Headers.TryGetValue(ProposalDecisions.Header, out var header))
        {
            if (!int.TryParse(header, out var proposalId)) return Refuse("Proposition invalide.");
            proposal = await db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId && p.TargetType == "exercise" && p.TargetId == id
                && p.Field == ExerciseDrafts.FeedbackField && p.Status == Proposal.Open);
            // RED-09 : un brouillon n'existe que pour son demandeur.
            if (proposal is null || !await gate.IsEnabledAsync(proposal.Feature) || !ProposalDecisions.SeenBy(proposal, Me))
                return NotFound(new { message = "Proposition introuvable ou déjà décidée." });
        }
        var feedback = dto.Feedback?.Trim() ?? "";
        if (proposal is not null && feedback.Length == 0) return Refuse("Un retour d'expérience accepté n'est pas vide.");
        if (feedback.Length > ExerciseDrafts.MaxFeedback) return Refuse($"Le retour d'expérience tient en {ExerciseDrafts.MaxFeedback} caractères.");
        (e.Feedback, e.UpdatedAt) = (feedback.Length == 0 ? null : feedback, DateTime.UtcNow);
        using (proposal is null ? null : AuditOrigin.Use(AuditEntry.AssistedDrafting))
            await db.SaveChangesAsync();
        if (proposal is not null)
            await ProposalDecisions.DecideAsync(db, proposal, feedback == proposal.After ? Proposal.Accepted : Proposal.Corrected, feedback, MyDisplay);
        return Ok(ContinuityExerciseView.From(e));
    }

    /// <summary>
    /// SCM-08 : Réalisé → Clos, par l'organisateur ou un gestionnaire du périmètre. Le retour d'expérience est exigé — celui
    /// de la clôture, sinon celui déjà rédigé ; chaque constat a sa suite, et un constat Majeur n'est pas accepté. L'exercice
    /// est alors figé.
    /// </summary>
    [HttpPost("closure")]
    public async Task<IActionResult> Close(int id, ExerciseClosureDto dto)
    {
        var (e, leads) = await FindAsync(id);
        if (e is null) return NotFound();
        if (!leads) return Forbid();
        if (e.Status != "Réalisé") return Refuse($"La clôture porte sur un exercice Réalisé : celui-ci est « {e.Status} ».");
        var feedback = string.IsNullOrWhiteSpace(dto.Feedback) ? e.Feedback : dto.Feedback.Trim();
        if (string.IsNullOrWhiteSpace(feedback)) return Refuse("Rédiger le retour d'expérience pour clore : ce qui a marché, ce qui a manqué, ce qui change.");
        if (feedback.Length > ExerciseDrafts.MaxFeedback) return Refuse($"Le retour d'expérience tient en {ExerciseDrafts.MaxFeedback} caractères.");
        var findings = await db.ExerciseFindings.AsNoTracking().Where(f => f.ExerciseId == id).OrderBy(f => f.Id).ToListAsync();
        static string Quote(ExerciseFinding f) => f.Text.Length > 80 ? f.Text[..80] + "…" : f.Text;
        if (findings.FirstOrDefault(f => f.FollowUp is null) is { } open) return Refuse($"Le constat « {Quote(open)} » n'a pas de suite.");
        if (findings.FirstOrDefault(f => f.Severity == "Majeur" && f.FollowUp == ExerciseFinding.Accepted) is { } major)
            return Refuse($"Le constat Majeur « {Quote(major)} » ne s'accepte pas : il exige une amélioration, un problème ou un changement.");
        (e.Feedback, e.Status, e.UpdatedAt) = (feedback, "Clos", DateTime.UtcNow);
        await db.SaveChangesAsync();
        return Ok(ContinuityExerciseView.From(e));
    }
}
