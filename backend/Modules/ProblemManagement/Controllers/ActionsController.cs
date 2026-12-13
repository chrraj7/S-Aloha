using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ProblemManagement;

[ApiController]
[Authorize(Policy = "User")]
public class ActionsController(AppDbContext db, PerimeterAccess access, Notifier notify) : ControllerBase
{
    /// <summary>PRB-31: action assigned → its R and its A (new assignments only).</summary>
    private async Task NotifyAssigneesAsync(CorrectiveAction a, IEnumerable<RaciAssignment> before)
    {
        var problem = await db.Problems.AsNoTracking().FirstAsync(p => p.Id == a.ProblemId);
        var ev = $"Corrective action assigned: {a.Title}";
        foreach (var r in a.Raci.Where(r => r.Role is "R" or "A"
                     && !before.Any(b => b.Role == r.Role && b.AssigneeType == r.AssigneeType
                                         && string.Equals(b.AssigneeId, r.AssigneeId, StringComparison.OrdinalIgnoreCase))))
            notify.ToPrincipal(problem, "problem", r.AssigneeType, r.AssigneeId, ev.Length > 200 ? ev[..200] : ev);
        await notify.SaveAsync();
    }

    private Task<int?> VisiblePerimeterAsync(int problemId) => ProblemScope.VisiblePerimeterAsync(db, access, problemId);

    /// <summary>All actions (cross-cutting follow-up), filterable by owner or status.</summary>
    [HttpGet("api/actions")]
    public async Task<IActionResult> All([FromQuery] string? assignee, [FromQuery] string? status)
    {
        var q = db.Actions.AsNoTracking()
            .Include(a => a.Raci).Include(a => a.Problem).AsQueryable();
        // PER-05: the actions of the problems of one's perimeters.
        var scope = await access.GetAsync();
        if (!scope.Global) { var ids = scope.Ids.ToList(); q = q.Where(a => ids.Contains(a.Problem!.PerimeterId)); }
        if (!string.IsNullOrEmpty(status)) q = q.Where(a => a.Status == status);
        if (!string.IsNullOrEmpty(assignee))
        {
            var key = assignee.ToLowerInvariant(); // the AD ignores case (M2)
            // PRB-26: my actions include those assigned to one of my AD groups.
            var groups = key == User.MeKey() ? User.GroupKeys() : [];
            q = q.Where(a => a.Raci.Any(r => r.AssigneeType == "Group"
                ? groups.Contains(r.AssigneeId.ToLower()) : r.AssigneeId.ToLower() == key));
        }
        var items = await q.OrderBy(a => a.DueDate).Select(a => new
        {
            a.Id, a.Title, a.Status, a.DueDate, a.CompletedAt,
            Problem = new { a.Problem!.Id, a.Problem.Reference, a.Problem.Title },
            a.Raci
        }).ToListAsync();
        // RACI assignments go out as DTOs (A2).
        var view = items.Select(i => new { i.Id, i.Title, i.Status, i.DueDate, i.CompletedAt, i.Problem, Raci = i.Raci.Select(RaciAssignmentView.From) });
        return Ok(view);
    }

    [HttpPost("api/problems/{problemId:int}/actions")]
    public async Task<IActionResult> Create(int problemId, ActionDto dto)
    {
        if (await VisiblePerimeterAsync(problemId) is null) return NotFound();
        var invalid = ProblemRules.CheckRaci(dto.Raci);
        if (invalid is not null) return BadRequest(new { message = invalid });

        var action = new CorrectiveAction
        {
            ProblemId = problemId, Title = dto.Title, Description = dto.Description,
            // A date received without a time zone ("2026-10-20") is read as UTC: Npgsql would refuse it (500).
            DueDate = Dates.Utc(dto.DueDate), CreatedBy = User.Identity?.Name ?? "",
            Raci = dto.Raci.Select(r => new RaciAssignment
            {
                Role = r.Role, AssigneeType = r.AssigneeType,
                AssigneeId = r.AssigneeId, AssigneeDisplayName = r.AssigneeDisplayName
            }).ToList()
        };
        var error = LengthError(action);
        if (error is not null) return BadRequest(new { message = error });
        db.Actions.Add(action);
        await db.SaveChangesAsync();
        await NotifyAssigneesAsync(action, []);
        return Ok(CorrectiveActionView.From(action));
    }

    [HttpPut("api/actions/{id:int}")]
    public async Task<IActionResult> Update(int id, ActionDto dto)
    {
        var a = await db.Actions.Include(x => x.Raci).FirstOrDefaultAsync(x => x.Id == id);
        var perimeter = a is null ? null : await VisiblePerimeterAsync(a.ProblemId);
        if (a is null || perimeter is null) return NotFound();

        // PRB-24: changing an action (title, description, due date, RACI) is reserved
        // to its R, its A or a manager (M7); updating its status stays open to everyone.
        // A member of the AD group named R or A has their rights (PRB-26).
        var isManager = (await access.GetAsync()).ManagerOn(perimeter.Value);   // PER-06
        var isRorA = a.Raci.Any(r => r.Role is "R" or "A" && User.Designates(r.AssigneeType, r.AssigneeId));
        if (!isManager && !isRorA && !StatusOnly(a, dto)) return Forbid();

        // PRB-02: closed status; PRB-17: the RACI rules also apply on update (#23).
        var invalid = Allowed.Check("Action status", dto.Status, ProblemRules.ActionStatuses, optional: true)
                      ?? ProblemRules.CheckRaci(dto.Raci);
        if (invalid is not null) return BadRequest(new { message = invalid });
        // PRB-25: an action only moves to Done with the agreement of its A (or of a manager);
        // its R moves it to In progress, then asks for approval.
        if (dto.Status == "Done" && a.Status != "Done" && !isManager && !IsAccountable(a))
            return StatusCode(403, new { message = "Only the approver (A) of the action or a manager declares it done: ask for approval." });
        a.Title = dto.Title; a.Description = dto.Description; a.DueDate = Dates.Utc(dto.DueDate);
        if (dto.Status != null && dto.Status != a.Status)
        {
            // Any decision on the status closes the approval request in progress.
            a.ApprovalRequestedAt = null; a.ApprovalRequestedBy = null;
            // PRB-18: CompletedAt set only on moving to Done, cleared on leaving it (#24);
            // renaming a done action does not change it.
            a.CompletedAt = dto.Status == "Done" ? DateTime.UtcNow : null;
            a.Status = dto.Status;
        }
        var raciBefore = a.Raci.Select(r => new RaciAssignment { Role = r.Role, AssigneeType = r.AssigneeType, AssigneeId = r.AssigneeId }).ToList();
        db.RaciAssignments.RemoveRange(a.Raci);
        a.Raci = dto.Raci.Select(r => new RaciAssignment
        {
            Role = r.Role, AssigneeType = r.AssigneeType,
            AssigneeId = r.AssigneeId, AssigneeDisplayName = r.AssigneeDisplayName
        }).ToList();
        var error = LengthError(a);
        if (error is not null) return BadRequest(new { message = error });
        await db.SaveChangesAsync();
        await NotifyAssigneesAsync(a, raciBefore);
        return Ok(CorrectiveActionView.From(a));
    }

    private bool IsAccountable(CorrectiveAction a) =>
        a.Raci.Any(r => r.Role == "A" && User.Designates(r.AssigneeType, r.AssigneeId));

    /// <summary>
    /// PRB-25: the R of an In progress action asks its A to approve it (notification to the A).
    /// </summary>
    [HttpPost("api/actions/{id:int}/request-approval")]
    public async Task<IActionResult> RequestApproval(int id)
    {
        var a = await db.Actions.Include(x => x.Raci).FirstOrDefaultAsync(x => x.Id == id);
        var perimeter = a is null ? null : await VisiblePerimeterAsync(a.ProblemId);
        if (a is null || perimeter is null) return NotFound();
        var isR = a.Raci.Any(r => r.Role == "R" && User.Designates(r.AssigneeType, r.AssigneeId));
        if (!isR && !(await access.GetAsync()).ManagerOn(perimeter.Value)) return Forbid();
        if (a.Status != "In progress")
            return BadRequest(new { message = "Move the action to In progress before asking for its approval." });
        if (!a.Raci.Any(r => r.Role == "A"))
            return BadRequest(new { message = "The action has no approver (A): appoint one in the RACI matrix." });
        a.ApprovalRequestedAt = DateTime.UtcNow;
        a.ApprovalRequestedBy = User.Identity?.Name;
        await db.SaveChangesAsync();
        var problem = await db.Problems.AsNoTracking().FirstAsync(p => p.Id == a.ProblemId);
        var ev = $"Approval requested: {a.Title}";
        foreach (var r in a.Raci.Where(r => r.Role == "A"))
            notify.ToPrincipal(problem, "problem", r.AssigneeType, r.AssigneeId, ev.Length > 200 ? ev[..200] : ev);
        await notify.SaveAsync();
        return Ok(CorrectiveActionView.From(a));
    }

    /// <summary>
    /// PRB-27, CHG-23: attaches to the action the change that implements its fix
    /// (created from the action by the interface) and links that change to the problem.
    /// </summary>
    [HttpPut("api/actions/{id:int}/change")]
    public async Task<IActionResult> SetChange(int id, ActionChangeDto dto)
    {
        var a = await db.Actions.Include(x => x.Raci).FirstOrDefaultAsync(x => x.Id == id);
        var perimeter = a is null ? null : await VisiblePerimeterAsync(a.ProblemId);
        if (a is null || perimeter is null) return NotFound();
        var scope = await access.GetAsync();
        var isRorA = a.Raci.Any(r => r.Role is "R" or "A" && User.Designates(r.AssigneeType, r.AssigneeId));
        if (!isRorA && !scope.ManagerOn(perimeter.Value)) return Forbid();
        var change = await db.Changes.AsNoTracking()
            .Where(c => c.Reference == dto.Reference.Trim().ToUpper())
            .Select(c => new { c.Id, c.Reference, c.PerimeterId }).FirstOrDefaultAsync();
        if (change is null || !scope.Sees(change.PerimeterId))
            return BadRequest(new { message = $"Change not found: {dto.Reference}." });
        a.ChangeId = change.Id; a.ChangeReference = change.Reference;
        var linked = await db.ItemLinks.AnyAsync(l =>
            (l.FromType == "problem" && l.FromId == a.ProblemId && l.ToType == "change" && l.ToId == change.Id) ||
            (l.FromType == "change" && l.FromId == change.Id && l.ToType == "problem" && l.ToId == a.ProblemId));
        if (!linked)
            db.ItemLinks.Add(new ItemLink { FromType = "problem", FromId = a.ProblemId, ToType = "change", ToId = change.Id, CreatedBy = User.Identity?.Name ?? "" });
        await db.SaveChangesAsync();
        return Ok(CorrectiveActionView.From(a));
    }

    /// <summary>True if the request only changes the status of the action.</summary>
    private static bool StatusOnly(CorrectiveAction a, ActionDto dto) =>
        dto.Title == a.Title && (dto.Description ?? "") == (a.Description ?? "")
        && Micro(Dates.Utc(dto.DueDate)) == Micro(Dates.Utc(a.DueDate))
        && dto.Raci.Count == a.Raci.Count
        && dto.Raci.All(r => a.Raci.Any(x => x.Role == r.Role && x.AssigneeType == r.AssigneeType
            && string.Equals(x.AssigneeId, r.AssigneeId, StringComparison.OrdinalIgnoreCase)));

    // PostgreSQL keeps the microsecond, a DateTime the tenth of a microsecond.
    private static long? Micro(DateTime? d) => d?.Ticks / 10;

    private static string? LengthError(CorrectiveAction a) =>
        Lengths.Check(a) ?? a.Raci.Select(Lengths.Check).FirstOrDefault(e => e is not null);

    [HttpDelete("api/actions/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await db.Actions.FindAsync(id);
        var perimeter = a is null ? null : await VisiblePerimeterAsync(a.ProblemId);
        if (a is null || perimeter is null) return NotFound();
        // Deleting an action: manager of the problem's perimeter (PER-06).
        if (!(await access.GetAsync()).ManagerOn(perimeter.Value)) return Forbid();
        db.Actions.Remove(a);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
