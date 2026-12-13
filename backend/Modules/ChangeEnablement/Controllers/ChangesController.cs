using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Records;
using SAloha.Api.Core.Notifications;

namespace SAloha.Api.Modules.ChangeEnablement;

[Route("api/changes")]
public class ChangesController(AppDbContext db) : RecordController<Change, ChangeDto, ChangeView>(db)
{
    protected override ChangeView View(Change e) => ChangeView.From(e);
    private const string StandardModel = "Standard model (pre-authorised)";

    protected override string Code => "CHG";
    protected override string LinkType => "change";
    protected override string[] Statuses => Change.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => Change.Transitions;

    protected override string? Apply(Change e, ChangeDto dto, bool creating)
    {
        var error = Allowed.Check("Change type", dto.ChangeType, Change.Types)
                    ?? Allowed.Check("Risk", dto.Risk, Change.Risks)
                    ?? Allowed.Check("Outcome", dto.Outcome, Change.Outcomes, optional: true);
        if (error is not null) return error;
        if (dto.PlannedStart is not null && dto.PlannedEnd is not null && dto.PlannedEnd < dto.PlannedStart)
            return "The planned end comes before the planned start.";
        e.ChangeType = dto.ChangeType!; e.Risk = dto.Risk!;
        e.PlannedStart = Dates.Utc(dto.PlannedStart); e.PlannedEnd = Dates.Utc(dto.PlannedEnd);
        e.ImplementationPlan = dto.ImplementationPlan ?? ""; e.BackoutPlan = dto.BackoutPlan ?? "";
        e.Outcome = string.IsNullOrEmpty(dto.Outcome) ? null : dto.Outcome;
        e.RejectionReason = string.IsNullOrWhiteSpace(dto.RejectionReason) ? null : dto.RejectionReason.Trim();
        // CHG-14, CHG-15: actual dates and post-implementation review.
        if (dto.ActualStart is not null && dto.ActualEnd is not null && dto.ActualEnd < dto.ActualStart)
            return "The actual end comes before the actual start.";
        e.ActualStart = Dates.Utc(dto.ActualStart); e.ActualEnd = Dates.Utc(dto.ActualEnd);
        e.PirNotes = string.IsNullOrWhiteSpace(dto.PirNotes) ? null : dto.PirNotes.Trim();
        e.ConflictComment = string.IsNullOrWhiteSpace(dto.ConflictComment) ? null : dto.ConflictComment.Trim();
        if (creating) e.StandardModelId = dto.StandardModelId;   // CHG-26: chosen at creation
        return null;
    }

    /// <summary>
    /// CHG-26: a Standard change is created from an active model, whose plans and risk it takes
    /// over (its authorisation comes from the model). Checked at creation, or when the type becomes Standard.
    /// </summary>
    protected override async Task<string?> ValidateAsync(Change e)
    {
        var becameStandard = e.ChangeType == "Standard"
            && (e.Id == 0 || Db.Entry(e).Property(x => x.ChangeType).OriginalValue != "Standard");
        if (!becameStandard) return null;
        var model = e.StandardModelId is int id ? await Db.StandardChangeModels.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id) : null;
        if (model is null) return "A Standard change is created from a standard model of the catalogue; otherwise, create a Normal change.";
        if (!model.Active) return $"The standard model “{model.Name}” is no longer offered.";
        if (model.SuspendedAt is not null)
            return $"The standard model “{model.Name}” is suspended since the failure of {model.SuspendedByChange}: create a Normal change until a manager reviews it.";
        FromModel(e, model);
        return null;
    }

    private static void FromModel(Change e, StandardChangeModel model)
    {
        e.ImplementationPlan = model.ImplementationPlan; e.BackoutPlan = model.BackoutPlan; e.Risk = model.Risk;
    }

    protected override async Task BeforeSaveAsync(Change e, bool creating)
    {
        // CHG-26: the record actually written also takes over the model's plans.
        if (creating && e.ChangeType == "Standard" && e.StandardModelId is int id
            && await Db.StandardChangeModels.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id) is { } model)
            FromModel(e, model);
        // CHG-27: the failure of a standard change suspends its model until a manager reviews it.
        if (!creating && e.Outcome == "Failed" && Db.Entry(e).Property(x => x.Outcome).OriginalValue != "Failed"
            && e.ChangeType == "Standard" && e.StandardModelId is int modelId
            && await Db.StandardChangeModels.FirstOrDefaultAsync(m => m.Id == modelId) is { SuspendedAt: null } failed)
        {
            (failed.SuspendedAt, failed.SuspendedByChangeId, failed.SuspendedByChange) = (DateTime.UtcNow, e.Id, e.Reference);
            Notify.ToManagers(e, LinkType, $"Standard model suspended: {failed.Name}");
        }
        // CHG-20: a new assessment starts again without a CAB decision; so does rewriting an
        // Assessed change, since an approval covers the content the approver saw (#324).
        if (!creating && e.Status == "Assessed"
            && (Db.Entry(e).Property(x => x.Status).OriginalValue != "Assessed" || EvaluationChanged(e)))
            Db.ChangeApprovals.RemoveRange(await Db.ChangeApprovals.Where(a => a.ChangeId == e.Id).ToListAsync());
    }

    /// <summary>Type, risk, plans or slot changed by this submission (the fields of CHG-07).</summary>
    private bool EvaluationChanged(Change e)
    {
        var entry = Db.Entry(e);
        return entry.Property(x => x.ChangeType).IsModified || entry.Property(x => x.Risk).IsModified
               || entry.Property(x => x.ImplementationPlan).IsModified || entry.Property(x => x.BackoutPlan).IsModified
               || entry.Property(x => x.PlannedStart).IsModified || entry.Property(x => x.PlannedEnd).IsModified;
    }

    /// <summary>
    /// The authorisation covers a precise change: changing its type, risk,
    /// plans or slot withdraws it (back to Assessed, waiting for the change
    /// authority). A standard change stays pre-authorised when it is only
    /// rescheduled: its authorisation comes from the model, not from the slot.
    /// </summary>
    protected override string? StatusAfterEdit(Change e, ChangeDto dto) => Modified(e, dto) ? "Assessed" : null;

    private static bool Modified(Change e, ChangeDto dto)
    {
        if (e.Status is not ("Authorised" or "Scheduled")) return false;
        var rescheduled = Dates.Utc(dto.PlannedStart) != e.PlannedStart || Dates.Utc(dto.PlannedEnd) != e.PlannedEnd;
        return dto.ChangeType != e.ChangeType || dto.Risk != e.Risk
               || (dto.ImplementationPlan ?? "") != e.ImplementationPlan
               || (dto.BackoutPlan ?? "") != e.BackoutPlan
               || (rescheduled && e.ChangeType != "Standard");
    }

    /// <summary>
    /// CHG-07: a manager's edit counts as authorisation, in their name — unless they are the
    /// requester (CHG-21, Admin excepted), the change falls to the CAB (CHG-20, Normal with High
    /// risk) or the new slot creates a conflict without a comment from the authority (CHG-22):
    /// back to Assessed, as for a User (decisions of 2026-10-29, #209 and #210).
    /// </summary>
    protected override async Task<string?> StatusAfterManagerEditAsync(Change e, ChangeDto dto)
    {
        if (!Modified(e, dto)) return null;
        if (!User.IsInRole("Admin") && string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase)) return "Assessed";
        if (dto.ChangeType == "Normal" && dto.Risk == "High") return "Assessed";
        if (await NewConflictAsync(e, dto)) return "Assessed";
        (e.AuthorizedAt, e.AuthorizedBy) = (DateTime.UtcNow, MyDisplay);
        return null;
    }

    /// <summary>CHG-22: the requested slot adds a conflict, and the authority's comment has not changed.</summary>
    private async Task<bool> NewConflictAsync(Change e, ChangeDto dto)
    {
        var (start, end) = (Dates.Utc(dto.PlannedStart), Dates.Utc(dto.PlannedEnd));
        if (start is null || (start == e.PlannedStart && end == e.PlannedEnd)) return false;
        var comment = string.IsNullOrWhiteSpace(dto.ConflictComment) ? null : dto.ConflictComment.Trim();
        if (comment is not null && comment != e.ConflictComment) return false;
        var before = (await ConflictsAsync()).GetValueOrDefault(e.Id, []).Select(c => c.ChangeId).ToHashSet();
        return (await ConflictsAsync((e.Id, start.Value, end))).GetValueOrDefault(e.Id, []).Any(c => !before.Contains(c.ChangeId));
    }

    // A standard change follows a model already assessed: it is pre-authorised.
    protected override string InitialStatus(Change e) => e.ChangeType == "Standard" ? "Authorised" : "Requested";

    protected override bool RequiresManager(string status) => status is "Authorised" or "Rejected";

    // A rejected change is finished: it is neither scheduled, nor implemented, nor closed.
    protected override async Task<string?> CheckStatusAsync(Change e, string status)
    {
        // Rules checked on entering the status: a change already in that status before them stays editable.
        var entering = e.Status != status;
        // Type before the submission: the guards that depend on the type are not bypassed by changing it (#323).
        var leavesUrgent = e.Id != 0 && Db.Entry(e).Property(x => x.ChangeType).OriginalValue == "Emergency" && e.ChangeType != "Emergency";
        // CHG-15: implemented as an emergency, it stays one; otherwise, turning it back to Normal, in one
        // submission or two, closes it without a post-implementation review. Likewise in the submission
        // that implements it: coming from Scheduled, it would also escape the freeze (CHG-25), checked on Scheduled only.
        if (leavesUrgent && (e.Status is "Implemented" or "Closed" || status is "Implemented" or "Closed"))
            return "An Emergency change stays Emergency for its implementation and closure: its post-implementation review is required at closure.";
        // § 4: Scheduled → Implemented and Implemented → Closed, by the owner (member of the owner
        // group) or a manager. Owner before the update: naming oneself and moving on in the same
        // submission is not enough (like REQ-25, #249).
        if (entering && status is ("Implemented" or "Closed") && e.Id != 0 && !IsManager)
        {
            var owner = Db.Entry(e);
            if (!User.Designates(owner.Property(x => x.OwnerType).OriginalValue, owner.Property(x => x.OwnerId).OriginalValue))
                return "Only the change owner or a manager implements and closes it.";
        }
        // CHG-07: an authorised, scheduled or implemented change is only reassigned by its owner
        // or a manager (without an owner, by a manager); otherwise the rule above could be
        // bypassed in two submissions.
        if (e.Status is "Authorised" or "Scheduled" or "Implemented" && ReassignedByThirdParty(e))
            return "Only the change owner or a manager reassigns it once the change is authorised; without an owner, a manager appoints one.";
        // CHG-14: actual dates.
        if (entering && status == "Implemented" && e.ActualStart is null)
            return "Fill in the actual start of the implementation.";
        if (entering && status == "Closed" && e.ActualEnd is null)
            return "Fill in the actual end of the implementation before closing the change.";
        // CHG-15: post-implementation review of an emergency or failed change.
        if (entering && status == "Closed" && (e.ChangeType == "Emergency" || e.Outcome == "Failed") && e.PirNotes is null)
            return "Write the post-implementation review (what happened, causes, lessons): it is required for an emergency or failed change.";
        // CHG-16: a normal or emergency change is assessed on the CIs it touches (impact analysis, CFG-20).
        // On assessment only (Requested → Assessed): the automatic return to Assessed of an
        // authorised then edited change (StatusAfterEdit) is not blocked.
        if (entering && status == "Assessed" && e.Status == "Requested" && e.ChangeType != "Standard"
            && (e.Id == 0 || !await ItemLinks.IsLinkedToAsync(Db, LinkType, e.Id, "ci")))
            return "Link at least one CI to the change (Links tab) to assess it: the impact analysis starts from it.";
        // CHG-20: Normal with High risk → the CAB authorises (two managers, POST /approvals).
        if (entering && status == "Authorised" && e.Id != 0 && e.RequiresCab)
            return "Normal change with high risk: it is authorised by the CAB, two different managers approve (CAB approvals).";
        // CHG-25: no slot in a freeze period, except an Emergency change.
        if (status == "Scheduled" && e.ChangeType != "Emergency" && e.PlannedStart is { } start && e.PlannedEnd is { } end)
        {
            // A change that leaves Emergency loses the exception: its slot is checked again.
            var moved = entering || e.Id == 0 || leavesUrgent
                || Db.Entry(e).Property(x => x.PlannedStart).OriginalValue != start || Db.Entry(e).Property(x => x.PlannedEnd).OriginalValue != end;
            var freeze = moved ? await Db.ChangeFreezes.AsNoTracking().Where(f => f.Start < end && f.End > start).OrderBy(f => f.Start).FirstOrDefaultAsync() : null;
            if (freeze is not null)
                return $"Slot within a freeze period ({freeze.Reason}, from {freeze.Start:dd/MM/yyyy HH:mm} to {freeze.End:dd/MM/yyyy HH:mm} UTC): only an emergency change is scheduled there.";
        }
        // CHG-22: authorising a change in calendar conflict requires a comment from the authority.
        if (entering && status == "Authorised" && e.Id != 0 && e.ConflictComment is null
            && (await ConflictsAsync()).GetValueOrDefault(e.Id) is { Count: > 0 } conflicts)
            return $"Schedule conflict with {string.Join(", ", conflicts.Select(c => $"{c.ChangeReference} (CI {c.CiReference})").Distinct())} : "
                   + "comment on the authorisation (why the conflict is acceptable or how it will be handled).";
        // CHG-21: separation of duties — the requester does not authorise their own change (except Admin).
        if (entering && status == "Authorised" && e.Id != 0 && !User.IsInRole("Admin")
            && string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase))
            return "The requester of a change cannot authorise it themselves: another manager decides.";
        return CheckBase(e, status);
    }

    private static string? CheckBase(Change e, string status)
    {
        if (status is "Scheduled" or "Implemented" or "Closed" && e.AuthorizedAt is null)
            return "The change must first be authorised by a manager.";
        // CHG-12: a normal or emergency change is assessed on its plans.
        if (status == "Assessed" && e.ChangeType != "Standard"
            && (string.IsNullOrWhiteSpace(e.ImplementationPlan) || string.IsNullOrWhiteSpace(e.BackoutPlan)))
            return "Fill in the implementation plan and the backout plan to assess the change.";
        // CHG-13: a complete slot for the calendar.
        if (status == "Scheduled" && (e.PlannedStart is null || e.PlannedEnd is null))
            return "Fill in the planned start and end to put the change on the schedule.";
        // CHG-17: a rejection needs a reason, which is passed on to the requester.
        if (status == "Rejected" && e.RejectionReason is null)
            return "Give a reason for the rejection: the reason is passed on to the requester.";
        if (status == "Closed" && e.Outcome is null)
            return "Fill in the outcome (Successful or Failed) before closing the change.";
        return null;
    }

    // CHG-24: change assessed → authority (managers); authorisation or rejection → requester and owner.
    protected override void OnNotify(Change e, string? from, Notifier n)
    {
        if (from is null) return;
        if (e.Status == "Assessed") n.ToManagers(e, LinkType, "Change to authorise");
        var ev = e.Status switch { "Authorised" => "Change authorised", "Rejected" => "Change rejected", _ => null };
        if (ev is null) return;
        n.ToCreator(e, LinkType, ev);
        n.ToOwner(e, LinkType, ev);
    }

    protected override void OnStatusChanged(Change e, string from)
    {
        if (e.Status == "Authorised" && e.AuthorizedAt is null)
        {
            e.AuthorizedAt = DateTime.UtcNow;
            e.AuthorizedBy = from == "" ? StandardModel : MyDisplay;
        }
        else if (e.Status is "Requested" or "Assessed" or "Rejected") { e.AuthorizedAt = null; e.AuthorizedBy = null; }
        e.ClosedAt = e.Status == "Closed" ? DateTime.UtcNow : null;
        // CHG-31: starting point of the follow-up of an implemented change that is not closed.
        if (e.Status == "Implemented" && from != "Implemented") e.ImplementedAt = DateTime.UtcNow;
    }

    // The register does not show the plans: they stay in the record.
    protected override async Task<IEnumerable<object>> ListItems(IQueryable<Change> q) =>
        (await q.Select(c => new
        {
            c.Id, c.Reference, c.Title, c.Status, c.ChangeType, c.Risk, c.PlannedStart, c.PlannedEnd,
            c.ActualEnd, c.OwnerId, c.OwnerDisplayName, c.CreatedAt
        }).ToListAsync())
        // CHG-14: planned end overrun, in the register too (computed after reading).
        .Select(c => new
        {
            c.Id, c.Reference, c.Title, c.Status, c.ChangeType, c.Risk, c.PlannedStart, c.PlannedEnd,
            c.ActualEnd, c.OwnerId, c.OwnerDisplayName, c.CreatedAt,
            Overrun = new Change { PlannedEnd = c.PlannedEnd, ActualEnd = c.ActualEnd, Status = c.Status }.Overrun
        });

    /// <summary>CHG-20: CAB decisions on a change (newest first).</summary>
    [HttpGet("{id:int}/approvals")]
    public async Task<IActionResult> Approvals(int id) =>
        await VisibleAsync(id)
            ? Ok(await Db.ChangeApprovals.AsNoTracking().Where(a => a.ChangeId == id).OrderByDescending(a => a.At).Select(a => ChangeApprovalView.From(a)).ToListAsync())
            : NotFound();

    /// <summary>
    /// CHG-20: a manager of the perimeter, other than the requester (CHG-21), approves or rejects
    /// an Assessed Normal change with High risk. Two distinct approvals authorise it; a single
    /// rejection, with a reason, rejects it. One decision per manager.
    /// </summary>
    [HttpPost("{id:int}/approvals")]
    public async Task<IActionResult> Decide(int id, ApprovalDto dto)
    {
        var e = await Db.Changes.FirstOrDefaultAsync(c => c.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        if (!IsManager) return Forbid();
        if (!e.RequiresCab) return BadRequest(new { message = "Only a normal change with high risk goes through the CAB." });
        if (e.Status != "Assessed") return BadRequest(new { message = "The CAB decides on an Assessed change." });
        if (string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "The requester does not sit on the CAB for their own change." });
        var comment = dto.Comment?.Trim() ?? "";
        if (!dto.Approve && comment == "") return BadRequest(new { message = "Give a reason for the rejection: the reason is passed on to the requester." });
        // CHG-22: approving a change in calendar conflict needs a comment.
        if (dto.Approve && comment == "" && (await ConflictsAsync()).GetValueOrDefault(id) is { Count: > 0 })
            return BadRequest(new { message = "Change in schedule conflict: comment on the approval (why the conflict is acceptable)." });
        if (await Db.ChangeApprovals.AnyAsync(a => a.ChangeId == id && a.Approver == Me))
            return Conflict(new { message = "You have already given your decision on this change." });
        var decision = new ChangeApproval { ChangeId = id, Approver = Me, ApproverDisplayName = MyDisplay, Approved = dto.Approve, Comment = comment };
        var error = Lengths.Check(decision);
        if (error is not null) return BadRequest(new { message = error });
        Db.ChangeApprovals.Add(decision);

        string? ev = null;
        if (!dto.Approve)
        {
            e.Status = "Rejected"; e.RejectionReason = $"Rejected by the CAB ({MyDisplay}): {comment}";
            ev = "Change rejected";
        }
        else
        {
            var approvers = await Db.ChangeApprovals.Where(a => a.ChangeId == id && a.Approved)
                .Select(a => a.ApproverDisplayName).ToListAsync();
            approvers.Add(MyDisplay);
            if (approvers.Distinct().Count() >= 2)
            {
                e.Status = "Authorised"; e.AuthorizedAt = DateTime.UtcNow;
                var by = $"CAB: {string.Join(", ", approvers.Distinct())}";
                e.AuthorizedBy = by.Length > 200 ? by[..200] : by;
                ev = "Change authorised";
            }
        }
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        if (ev is not null)
        {
            var n = Notify;
            n.ToCreator(e, LinkType, ev); n.ToOwner(e, LinkType, ev);
            await n.SaveAsync();
        }
        return Ok(new { e.Status, e.AuthorizedBy, Decision = ChangeApprovalView.From(decision) });
    }

    /// <summary>Change calendar: scheduled changes that are not rejected, from a date.</summary>
    /// <remarks>F15, finding 32: <c>to</c> bounds the window (navigable calendar); without it, everything after <c>from</c>.</remarks>
    [HttpGet("schedule")]
    public async Task<IActionResult> Schedule([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var start = Dates.Utc(from) ?? Clock.StartOfDayUtc(Clock.Today.AddDays(-7));
        var end = Dates.Utc(to);
        var items = await (await InScopeAsync(Db.Changes.AsNoTracking()))
            .Where(c => c.PlannedStart != null && c.Status != "Rejected"
                        && (c.PlannedEnd ?? c.PlannedStart) >= start && (end == null || c.PlannedStart < end))
            .OrderBy(c => c.PlannedStart)
            .Select(c => new
            {
                c.Id, c.Reference, c.Title, c.Status, c.ChangeType, c.Risk,
                c.PlannedStart, c.PlannedEnd, c.OwnerDisplayName
            })
            .ToListAsync();
        var conflicts = await ConflictsAsync();
        var visible = await VisibleChangeIdsAsync();
        return Ok(items.Select(c => new
        {
            c.Id, c.Reference, c.Title, c.Status, c.ChangeType, c.Risk, c.PlannedStart, c.PlannedEnd,
            c.OwnerDisplayName, Conflicts = Visible(conflicts.GetValueOrDefault(c.Id, []), visible)
        }));
    }

    /// <summary>Calendar conflicts of a change (empty if it has none).</summary>
    [HttpGet("{id:int}/conflicts")]
    public async Task<IActionResult> Conflicts(int id) =>
        await VisibleAsync(id)
            ? Ok(Visible((await ConflictsAsync()).GetValueOrDefault(id, []), await VisibleChangeIdsAsync()))
            : NotFound();

    /// <summary>PER-08: a conflict with a change of another perimeter is flagged without describing it.</summary>
    private async Task<HashSet<int>?> VisibleChangeIdsAsync() =>
        (await ScopeAsync()).Global ? null
            : (await (await InScopeAsync(Db.Changes.AsNoTracking())).Select(c => c.Id).ToListAsync()).ToHashSet();

    private static List<Conflict> Visible(List<Conflict> list, HashSet<int>? visible) =>
        visible is null ? list : list.Select(c => visible.Contains(c.ChangeId) ? c
            : c with { ChangeId = 0, ChangeReference = "Other perimeter", ChangeTitle = "Change in another perimeter" }).ToList();

    /// <summary>Conflict: another change scheduled on the same CI, in an overlapping slot.</summary>
    public record Conflict(int CiId, string CiReference, string CiTitle, int ChangeId, string ChangeReference, string ChangeTitle);

    /// <summary>
    /// Two changes that are not rejected are in conflict if they are linked to the same
    /// CI (links across practices) and their slots overlap. Without a planned end, a
    /// change takes one hour.
    /// </summary>
    private async Task<Dictionary<int, List<Conflict>>> ConflictsAsync((int Id, DateTime Start, DateTime? End)? draft = null)
    {
        var planned = (await Db.Changes.AsNoTracking()
                .Where(c => c.PlannedStart != null && c.Status != "Rejected")
                .Select(c => new { c.Id, c.Reference, c.Title, c.PlannedStart, c.PlannedEnd })
                .ToListAsync())
            .ToDictionary(c => c.Id, c => (c.Reference, c.Title, Start: c.PlannedStart!.Value,
                                           End: c.PlannedEnd ?? c.PlannedStart!.Value.AddHours(1)));
        // Slot not saved yet (update in progress, CHG-22) instead of the one in the database.
        if (draft is { } d && planned.TryGetValue(d.Id, out var current))
            planned[d.Id] = (current.Reference, current.Title, d.Start, d.End ?? d.Start.AddHours(1));
        // Links are read both ways: change → CI or CI → change.
        var touches = (await Db.ItemLinks.AsNoTracking()
                .Where(l => (l.FromType == "change" && l.ToType == "ci") || (l.FromType == "ci" && l.ToType == "change"))
                .ToListAsync())
            .Select(l => l.FromType == "change" ? (Change: l.FromId, Ci: l.ToId) : (Change: l.ToId, Ci: l.FromId))
            .Where(t => planned.ContainsKey(t.Change)).Distinct().ToList();

        var ciIds = touches.Select(t => t.Ci).Distinct().ToList();
        var cis = await ItemLinks.ByType("ci")!.Query(Db).Where(c => ciIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        var result = new Dictionary<int, List<Conflict>>();
        foreach (var onCi in touches.Where(t => cis.ContainsKey(t.Ci)).GroupBy(t => t.Ci))
        {
            var ci = cis[onCi.Key];
            var changes = onCi.Select(t => t.Change).ToList();
            foreach (var a in changes)
                foreach (var b in changes.Where(b => b != a))
                {
                    var (pa, pb) = (planned[a], planned[b]);
                    if (pa.Start < pb.End && pb.Start < pa.End)
                    {
                        if (!result.TryGetValue(a, out var list)) result[a] = list = [];
                        list.Add(new Conflict(ci.Id, ci.Reference, ci.Title, b, pb.Reference, pb.Title));
                    }
                }
        }
        return result;
    }
}
