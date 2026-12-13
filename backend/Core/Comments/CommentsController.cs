using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Core.Records;
using SAloha.Api.Modules.ServiceRequestManagement;

namespace SAloha.Api.Core.Comments;

/// <summary>
/// Comment thread of a record (SOC-24). A **public** comment is read by whoever sees the record; a
/// **work note** by those who handle it: whoever sees it in their perimeters, except the requesting
/// side (reporter, beneficiary of a request) when they are neither owner (in person or through
/// their group) nor manager of the perimeter.
/// </summary>
[ApiController]
[Route("api/comments")]
[Authorize(Policy = "User")]
public class CommentsController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";

    /// <summary>The record if it is visible, and the right to read and write work notes.</summary>
    private async Task<(Record? Record, bool Notes)> ResolveAsync(string type, int id)
    {
        var kind = ItemLinks.ByType(type);
        var records = ItemLinks.Records(db, type);
        if (kind is null || records is null) return (null, false);
        var target = await kind.Query(db).FirstOrDefaultAsync(t => t.Id == id);
        var scope = await access.GetAsync();
        if (target is null || !scope.Sees(target)) return (null, false);
        var r = await records.AsNoTracking().FirstAsync(x => x.Id == id);
        return (r, NotesAllowed(scope, User.MeKey(), User.GroupKeys(), r));
    }

    /// <summary>
    /// SOC-24: reading and writing the work notes of a visible record. Shared with the reads of assisted drafting,
    /// which apply it to the requester's rights (RED-03, RED-05).
    /// </summary>
    public static bool NotesAllowed(PerimeterScope scope, string me, IReadOnlyCollection<string> groups, Record r)
    {
        var handler = scope.ManagerOn(r.PerimeterId) || Principals.Designates(me, groups, r.OwnerType, r.OwnerId);
        var requester = r.CreatedBy.ToLowerInvariant() == me
                        || (r is ServiceRequest sr && (sr.RequestedFor ?? "").ToLowerInvariant() == me);
        return scope.Sees(r.PerimeterId) && (handler || !requester);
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
        var error = Allowed.Check("Visibility", visibility, Comment.Visibilities);
        if (error is not null) return BadRequest(new { message = error });
        if (visibility == Comment.WorkNote && !notes) return Forbid();
        var body = dto.Body?.Trim() ?? "";
        if (body.Length == 0) return BadRequest(new { message = "The comment is empty." });
        if (body.Length > Comment.MaxBody) return BadRequest(new { message = $"A comment has {Comment.MaxBody} characters at most." });
        var c = new Comment
        {
            TargetType = dto.Type, TargetId = dto.Id, Visibility = visibility, Body = body,
            Author = Me, AuthorDisplayName = User.FindFirst("displayName")?.Value ?? Me
        };
        db.Comments.Add(c);
        await db.SaveChangesAsync();
        return Ok(CommentView.From(c));
    }

    /// <summary>Removing a comment: its author or an Admin.</summary>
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
