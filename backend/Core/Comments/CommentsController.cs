using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Audit;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Links;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Core.Records;
using Tafarina.Api.Modules.ServiceRequestManagement;

namespace Tafarina.Api.Core.Comments;

/// <summary>
/// Fil de commentaires d'un enregistrement (SOC-24). Un commentaire **public** se lit par
/// quiconque voit l'enregistrement ; une **note de travail** par ceux qui le traitent :
/// quiconque le voit dans ses périmètres, sauf le côté demandeur (déclarant, bénéficiaire
/// d'une demande) quand il n'est ni responsable désigné par un autre que lui (en personne ou
/// par son groupe) ni gestionnaire du périmètre.
/// </summary>
[ApiController]
[Route("api/comments")]
[Authorize(Policy = "User")]
public class CommentsController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";

    /// <summary>L'enregistrement s'il est visible, et le droit de lire et d'écrire des notes de travail.</summary>
    private async Task<(Record? Record, bool Notes)> ResolveAsync(string type, int id)
    {
        var kind = ItemLinks.ByType(type);
        var records = ItemLinks.Records(db, type);
        if (kind is null || records is null) return (null, false);
        var target = await kind.Query(db).FirstOrDefaultAsync(t => t.Id == id);
        var scope = await access.GetAsync();
        if (target is null || !scope.Sees(target)) return (null, false);
        var r = await records.AsNoTracking().FirstAsync(x => x.Id == id);
        return (r, await NotesAllowedAsync(db, scope, User.MeKey(), User.GroupKeys(), type, r));
    }

    /// <summary>
    /// SOC-24 : lire et écrire les notes de travail d'un enregistrement visible. Partagé avec les lectures de la rédaction
    /// assistée, qui l'appliquent aux droits du demandeur (RED-03, RED-05).
    /// </summary>
    public static async Task<bool> NotesAllowedAsync(AppDbContext db, PerimeterScope scope, string me, IReadOnlyCollection<string> groups,
        string type, Record r)
    {
        if (!scope.Sees(r.PerimeterId)) return false;
        var requester = r.CreatedBy.ToLowerInvariant() == me
                        || (r is ServiceRequest sr && (sr.RequestedFor ?? "").ToLowerInvariant() == me);
        if (!requester || scope.ManagerOn(r.PerimeterId)) return true;
        return Principals.Designates(me, groups, r.OwnerType, r.OwnerId) && await DesignatedByAnotherAsync(db, me, type, r);
    }

    /// <summary>
    /// Qui a désigné le responsable actuel : l'auteur du dernier changement de responsable au journal
    /// d'audit (SOC-20), à défaut celui de la création. Sans trace d'un tiers, le côté demandeur s'est
    /// désigné lui-même.
    /// </summary>
    private static async Task<bool> DesignatedByAnotherAsync(AppDbContext db, string me, string type, Record r)
    {
        var by = await db.AuditEntries.AsNoTracking()
            .Where(a => a.EntityType == type && a.EntityId == r.Id && (a.Field == AuditEntry.OwnerName || a.Field == AuditEntry.OwnerKey))
            .OrderByDescending(a => a.At).ThenByDescending(a => a.Id).Select(a => a.Author).FirstOrDefaultAsync();
        return (by ?? r.CreatedBy).ToLowerInvariant() != me;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string type, [FromQuery] int id)
    {
        var (record, notes) = await ResolveAsync(type, id);
        if (record is null) return NotFound();
        var comments = await db.Comments.AsNoTracking()
            .Where(c => c.TargetType == type && c.TargetId == id && (notes || c.Visibility == Comment.Public))
            .OrderBy(c => c.CreatedAt).Select(c => CommentView.From(c)).ToListAsync();
        return Ok(new { Comments = comments, CanWriteNotes = notes });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CommentDto dto)
    {
        var (record, notes) = await ResolveAsync(dto.Type, dto.Id);
        if (record is null) return NotFound();
        var visibility = string.IsNullOrEmpty(dto.Visibility) ? Comment.Public : dto.Visibility;
        var error = Allowed.Check("Visibilité", visibility, Comment.Visibilities);
        if (error is not null) return BadRequest(new { message = error });
        if (visibility == Comment.WorkNote && !notes) return Forbid();
        var body = dto.Body?.Trim() ?? "";
        if (body.Length == 0) return BadRequest(new { message = "Le commentaire est vide." });
        if (body.Length > Comment.MaxBody) return BadRequest(new { message = $"Un commentaire compte au plus {Comment.MaxBody} caractères." });
        var c = new Comment
        {
            TargetType = dto.Type, TargetId = dto.Id, Visibility = visibility, Body = body,
            Author = Me, AuthorDisplayName = User.FindFirst("displayName")?.Value ?? Me
        };
        db.Comments.Add(c);
        await db.SaveChangesAsync();
        return Ok(CommentView.From(c));
    }

    /// <summary>Retirer un commentaire : son auteur ou un Admin.</summary>
    [HttpDelete("{commentId:int}")]
    public async Task<IActionResult> Delete(int commentId)
    {
        var c = await db.Comments.FindAsync(commentId);
        if (c is null) return NotFound();
        var (record, notes) = await ResolveAsync(c.TargetType, c.TargetId);
        if (record is null || (c.Visibility == Comment.WorkNote && !notes)) return NotFound();
        if (!User.IsInRole("Admin") && !string.Equals(c.Author, Me, StringComparison.OrdinalIgnoreCase)) return Forbid();
        db.Comments.Remove(c);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
