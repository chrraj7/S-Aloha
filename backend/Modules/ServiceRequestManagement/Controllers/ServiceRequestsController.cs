using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Itil;
using Microsoft.AspNetCore.Mvc;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;
using SAloha.Api.Core.Notifications;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Auth;

namespace SAloha.Api.Modules.ServiceRequestManagement;

[Route("api/requests")]
public class ServiceRequestsController(AppDbContext db, SAloha.Api.Core.Organisation.OrganisationClock clock) : RecordController<ServiceRequest, ServiceRequestDto, ServiceRequestView>(db)
{
    protected override ServiceRequestView View(ServiceRequest e) => ServiceRequestView.From(e, clock.Today, clock.StartOfDayUtc(clock.Today));
    protected override string Code => "REQ";
    protected override string LinkType => "request";
    protected override string[] Statuses => ServiceRequest.Statuses;
    /// <summary>Register sorted by due date (<c>sort=dueDate</c>); a request without a due date comes after the others.</summary>
    protected override IOrderedQueryable<ServiceRequest>? SortBy(IQueryable<ServiceRequest> q, string key, bool descending)
    {
        if (key != "dueDate") return null;
        var dated = q.OrderBy(r => r.DueDate == null);
        return descending ? dated.ThenByDescending(r => r.DueDate) : dated.ThenBy(r => r.DueDate);
    }
    protected override IReadOnlyDictionary<string, string[]> Transitions => ServiceRequest.Transitions;

    protected override string? Apply(ServiceRequest e, ServiceRequestDto dto, bool creating)
    {
        // REQ-20: the model is chosen at creation; it gives the requested item and the service.
        if (creating) e.CatalogItemId = dto.CatalogItemId;
        if (string.IsNullOrWhiteSpace(dto.RequestedItem) && e.CatalogItemId is null) return "Specify the requested item, or choose a template from the catalogue.";
        e.RequestedItem = dto.RequestedItem?.Trim() ?? "";
        // REQ-07: the beneficiary is the requester by default; a request for someone else keeps both.
        if (!string.IsNullOrWhiteSpace(dto.RequestedFor))
            (e.RequestedFor, e.RequestedForDisplayName) = (dto.RequestedFor.Trim(), dto.RequestedForDisplayName ?? dto.RequestedFor.Trim());
        else if (creating) (e.RequestedFor, e.RequestedForDisplayName) = (Me, MyDisplay);
        e.ContestReason = string.IsNullOrWhiteSpace(dto.ContestReason) ? null : dto.ContestReason.Trim();
        // REQ-22: the due date of a request from a model with a target time is computed; only a
        // manager changes it afterwards. Without a target time, the desired due date stays free.
        var due = Dates.Utc(dto.DueDate);
        // The form only shows the day and sends it back at midnight UTC: the same day is not a
        // change, and the computed time is kept (REQ-41 compares to the hour).
        var sameDay = due is { TimeOfDay.Ticks: 0 } && due?.Date == e.DueDate?.Date;
        // The model's target time is only known by reading the database: refusal in ValidateAsync.
        _dueChangedByUser = !creating && !IsManager && due != e.DueDate && !sameDay;
        if (creating || e.CatalogItemId is null || (due != e.DueDate && !sameDay)) e.DueDate = due;
        e.RejectionReason = string.IsNullOrWhiteSpace(dto.RejectionReason) ? null : dto.RejectionReason.Trim();
        // The record only sends the catalogue service: without it or a label in the body, the
        // recorded label outside the catalogue (SLM-10) is kept, otherwise REQ-04 would see a change
        // in it. The label of a catalogue service that is removed goes with it.
        if (dto.AffectedService is not null || dto.ServiceId is not null || e.ServiceId is not null) e.AffectedService = dto.AffectedService ?? "";
        e.ServiceId = dto.ServiceId;
        return null;
    }

    // SLM-10: service of the catalogue (checked here, copied onto the record just before writing).
    protected override async Task<string?> ValidateAsync(ServiceRequest e)
    {
        var item = await ItemAsync(e);
        if (e.CatalogItemId is not null && item is null) return "Choose a template from the request catalogue.";
        if (_dueChangedByUser && item?.TargetHours is not null)
            return "Only a manager changes the due date of a request from a template with a target time.";
        if (e.Id == 0 && item is { Active: false }) return $"The template “{item.Name}” is no longer offered.";
        _preApproved = e.Id == 0 && item is { RequiresApproval: false };
        FromItem(e, item);
        var error = await ServiceCatalog.ResolveAsync(Db, e);
        return error ?? (e.Id == 0 ? null : CheckReworded(e));
    }

    /// <summary>
    /// Decision of 2026-11-09 (#257): the beneficiary only changes through the requester or a
    /// manager (REQ-10, REQ-32 give them rights); item, service and beneficiary no longer change
    /// on a Fulfilled or Closed request; on an Approved or In progress request, changing them
    /// takes it back to Submitted, which clears the approval (REQ-04). Compared with the saved
    /// values, after the model has been applied and the service resolved.
    /// </summary>
    private string? CheckReworded(ServiceRequest e)
    {
        var entry = Db.Entry(e);
        var beneficiary = !string.Equals(entry.Property(x => x.RequestedFor).OriginalValue, e.RequestedFor, StringComparison.OrdinalIgnoreCase);
        if (beneficiary && !IsManager && !string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase))
            return "Only the requester or a manager changes the request's beneficiary.";
        var reworded = beneficiary
            || entry.Property(x => x.RequestedItem).OriginalValue != e.RequestedItem
            || entry.Property(x => x.ServiceId).OriginalValue != e.ServiceId
            || !string.Equals(entry.Property(x => x.AffectedService).OriginalValue, e.AffectedService, StringComparison.OrdinalIgnoreCase);
        if (reworded && e.Status is "Fulfilled" or "Closed")
            return $"Request {e.Status.ToLowerInvariant()}: the requested item, the service and the beneficiary no longer change; submit a new request.";
        _reworded = reworded && e.Status is "Approved" or "In progress";
        return null;
    }

    private bool _reworded;

    // REQ-04: item, service or beneficiary changed after the approval → Submitted (approval cleared).
    protected override string? StatusAfterValidation(ServiceRequest e) => _reworded ? "Submitted" : null;

    private bool _preApproved;
    private bool _dueChangedByUser;

    private async Task<RequestCatalogItem?> ItemAsync(ServiceRequest e) =>
        e.CatalogItemId is int id ? await Db.RequestCatalogItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id) : null;

    /// <summary>REQ-20: requested item and service taken from the model when the request does not give them.</summary>
    private static void FromItem(ServiceRequest e, RequestCatalogItem? item)
    {
        if (item is null) return;
        if (string.IsNullOrWhiteSpace(e.RequestedItem)) e.RequestedItem = item.Name;
        if (e.ServiceId is null && string.IsNullOrWhiteSpace(e.AffectedService)) e.ServiceId = item.ServiceId;
    }

    // REQ-21: a model without approval creates the request directly Approved.
    protected override string InitialStatus(ServiceRequest e) => _preApproved ? "Approved" : base.InitialStatus(e);

    /// <summary>
    /// On approval (or on a pre-approved creation): due date = now + the model's target time, in
    /// the service hours of its service (REQ-22, SLM-14); the model's fulfilment group becomes the
    /// owner, if there is none (REQ-23).
    /// </summary>
    protected override async Task BeforeSaveAsync(ServiceRequest e, bool creating)
    {
        var item = await ItemAsync(e);
        FromItem(e, item);
        await ServiceCatalog.ResolveAsync(Db, e);
        var approvedNow = e.Status == "Approved" && (creating || Db.Entry(e).Property(x => x.Status).OriginalValue != "Approved");
        if (item is null || !approvedNow) return;
        if (item.TargetHours is int hours)
        {
            var calendar = item.ServiceId is int sid
                ? (await Db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sid))?.Calendar(clock.Zone) ?? ServiceCalendar.AlwaysOpen
                : ServiceCalendar.AlwaysOpen;
            e.DueDate = calendar.Add(DateTime.UtcNow, TimeSpan.FromHours(hours));
        }
        if (string.IsNullOrWhiteSpace(e.OwnerId) && item.FulfillmentGroup is { } group)
        {
            e.OwnerType = "Group"; e.OwnerId = group; e.OwnerDisplayName = group;
        }
        _tasksFrom = item.Id;
        // Approval of an existing request: tasks written with it; at creation, afterwards (OnCreatedAsync).
        if (!creating) await CreateTasksAsync(e, save: false);
    }

    /// <summary>REQ-24: model whose predefined tasks are to be copied after writing.</summary>
    private int? _tasksFrom;

    /// <summary>
    /// REQ-24: on approval, the predefined tasks of the model are created on the request, once,
    /// each with its owner (failing that, the request's).
    /// </summary>
    private async Task CreateTasksAsync(ServiceRequest e, bool save = true)
    {
        if (_tasksFrom is not int itemId || await Db.RequestTasks.AnyAsync(t => t.RequestId == e.Id && t.FromCatalog)) return;
        var templates = await Db.RequestCatalogTasks.AsNoTracking().Where(t => t.CatalogItemId == itemId).OrderBy(t => t.Order).ToListAsync();
        if (templates.Count == 0) return;
        Db.RequestTasks.AddRange(templates.Select(t => new RequestTask
        {
            RequestId = e.Id, Title = t.Title, Order = t.Order, FromCatalog = true, CreatedBy = Me,
            OwnerType = t.OwnerId is null ? e.OwnerType : t.OwnerType, OwnerId = t.OwnerId ?? e.OwnerId,
            OwnerDisplayName = t.OwnerId is null ? e.OwnerDisplayName : t.OwnerDisplayName
        }));
        if (save) await Db.SaveChangesAsync();
    }

    protected override Task OnCreatedAsync(ServiceRequest e) => CreateTasksAsync(e);

    protected override bool RequiresManager(string status) => status is "Approved" or "Rejected";

    // A rejected request is finished: it is neither handled nor closed.
    /// <summary>
    /// REQ-25: fulfilled, all its tasks are done or cancelled; declared by the owner (member of
    /// the owner group) or a manager (§ 4).
    /// </summary>
    protected override async Task<string?> CheckStatusAsync(ServiceRequest e, string status)
    {
        // REQ-25: a request in progress is only reassigned by its owner or a manager;
        // otherwise the rule below could be bypassed in two submissions.
        if (e.Status == "In progress" && ReassignedByThirdParty(e))
            return "Only the request owner or a manager reassigns it once the request is in progress.";
        if (status == "Fulfilled" && e.Status != "Fulfilled" && e.Id != 0)
        {
            // Owner before the update: naming oneself and fulfilling in the same submission is not enough.
            var owner = Db.Entry(e);
            if (!IsManager && !User.Designates(owner.Property(x => x.OwnerType).OriginalValue, owner.Property(x => x.OwnerId).OriginalValue))
                return "Only the request owner or a manager declares it fulfilled.";
            var open = await Db.RequestTasks.Where(t => t.RequestId == e.Id && !RequestTask.Finished.Contains(t.Status)).Select(t => t.Title).ToListAsync();
            if (open.Count > 0)
                return $"Tasks still open ({string.Join(", ", open.Select(t => $"“{t}”"))}): complete or cancel them before fulfilling the request.";
        }
        return CheckStatus(e, status);
    }

    protected override string? CheckStatus(ServiceRequest e, string status)
    {
        if (e.ApprovedAt is null && status is "In progress" or "Fulfilled" or "Closed")
            return "The request must first be approved by a manager.";
        // REQ-13: a request in progress has someone to fulfil it. The model's fulfilment group is
        // already the owner on approval (REQ-23): what remains is the free request. The rule holds
        // on the target status, not on a transition: starting the handling, dispute (REQ-10), and
        // owner removed from a request already In progress. Only an In progress request that had no
        // owner before the rule stays editable as it is.
        if (status == "In progress" && string.IsNullOrWhiteSpace(e.OwnerId)
            && (e.Status != "In progress" || !string.IsNullOrWhiteSpace(Db.Entry(e).Property(x => x.OwnerId).OriginalValue)))
            return e.Status == "In progress"
                ? "A request In progress keeps an owner: appoint another one rather than remove them."
                : "Appoint the request owner before moving it to In progress.";
        // REQ-06: a rejection needs a reason, which is passed on to the requester.
        if (status == "Rejected" && e.RejectionReason is null)
            return "Give a reason for the rejection: the reason is passed on to the requester.";
        // REQ-09: cancellation by the requester or a manager.
        if (status == "Cancelled" && !IsManager && !string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase))
            return "Only the requester or a manager can cancel the request.";
        // REQ-11: closure is the requester's (or a manager's) confirmation; otherwise automatic.
        if (status == "Closed" && e.Status != "Closed" && !IsManager && !string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase))
            return "Only the requester or a manager confirms the closure; without a dispute, it is automatic 5 working days after fulfilment.";
        // REQ-10: dispute of a fulfilled request — requester, beneficiary or manager,
        // with a reason, within 5 working days.
        if (e.Status == "Fulfilled" && status == "In progress")
        {
            if (!IsManager && !string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(e.RequestedFor, Me, StringComparison.OrdinalIgnoreCase))
                return "Only the requester, the beneficiary or a manager can dispute a fulfilled request.";
            if (e.ContestReason is null) return "Give a reason for the dispute: what does not match the request.";
            if (e.FulfilledAt is { } at && DateTime.UtcNow > Dates.AddBusinessDays(at, ServiceRequest.ContestBusinessDays))
                return $"Dispute period exceeded ({ServiceRequest.ContestBusinessDays} working days): submit a new request.";
        }
        return null;
    }

    // REQ-31: submission → approvers; approval, rejection, fulfilment → requester and beneficiary.
    protected override void OnNotify(ServiceRequest e, string? from, Notifier n)
    {
        // REQ-21: a pre-approved request waits for no approver.
        if (from == "") { if (e.Status == "Submitted") n.ToManagers(e, LinkType, "Request to approve"); return; }
        if (from is null) return;
        // REQ-04: sent back to Submitted by an update after the approval → approvers.
        if (e.Status == "Submitted") { n.ToManagers(e, LinkType, "Request to approve"); return; }
        // REQ-10: a dispute → owner.
        if (from == "Fulfilled" && e.Status == "In progress") { n.ToOwner(e, LinkType, "Request disputed"); return; }
        var ev = e.Status switch { "Approved" => "Request approved", "Rejected" => "Request rejected", "Fulfilled" => "Request fulfilled", _ => null };
        if (ev is null) return;
        n.ToCreator(e, LinkType, ev);
        n.ToUser(e, LinkType, e.RequestedFor, ev);
    }

    protected override void OnStatusChanged(ServiceRequest e, string from)
    {
        if (e.Status == "Approved") { e.ApprovedAt = DateTime.UtcNow; e.ApprovedBy = from == "" && _preApproved ? "Pre-approved template" : MyDisplay; }
        else if (e.Status is "Submitted" or "Rejected") { e.ApprovedAt = null; e.ApprovedBy = null; }
        e.FulfilledAt = e.Status is "Fulfilled" or "Closed" && e.ApprovedAt is not null
            ? e.FulfilledAt ?? DateTime.UtcNow : null;
        e.ClosedAt = e.Status == "Closed" ? DateTime.UtcNow : null;
        e.CancelledAt = e.Status == "Cancelled" ? DateTime.UtcNow : null;
        // REQ-10: the reason for a dispute applies until the next fulfilment (the history keeps it).
        if (e.Status == "Fulfilled") e.ContestReason = null;
    }

    /// <summary>
    /// REQ-12: a request that reveals a non-standard need is requalified — a change (or an
    /// incident) is created, linked to the request, then the request is cancelled with this reason.
    /// Same rights and statuses as cancellation (REQ-09): requester or manager, before In progress.
    /// </summary>
    [HttpPost("{id:int}/requalify")]
    public async Task<IActionResult> Requalify(int id, RequalifyDto dto)
    {
        var e = await Db.ServiceRequests.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        await ScopeAsync();
        ActOn(e.PerimeterId);
        if (!IsManager && !string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase)) return Forbid();
        if (dto.Target is not ("change" or "incident")) return BadRequest(new { message = "Requalify as a change (“change”) or an incident (“incident”)." });
        if (e.Status is not ("Submitted" or "Approved"))
            return BadRequest(new { message = $"Request {e.Status.ToLowerInvariant()}: only a Submitted or Approved request is requalified." });
        var reason = dto.Reason?.Trim();
        if (string.IsNullOrEmpty(reason)) return BadRequest(new { message = "Give a reason for the requalification: what makes the need non-standard." });

        Core.Records.Record target = dto.Target == "change"
            ? await References.CreateAsync(Db, "CHG", () => new ChangeEnablement.Change
            {
                PerimeterId = e.PerimeterId, Title = e.Title, Description = $"{e.Description}\n\nRequalified from {e.Reference}: {reason}".Trim(),
                Status = "Requested", ChangeType = "Normal", Risk = "Medium", CreatedBy = Me, CreatedByDisplayName = MyDisplay
            })
            : await References.CreateAsync(Db, "INC", () => new IncidentManagement.Incident
            {
                PerimeterId = e.PerimeterId, Title = e.Title, Description = $"{e.Description}\n\nRequalified from {e.Reference}: {reason}".Trim(),
                Status = "New", Impact = "Medium", Urgency = "Medium", Priority = Priority.Compute("Medium", "Medium"),
                ServiceId = e.ServiceId, AffectedService = e.AffectedService, CreatedBy = Me, CreatedByDisplayName = MyDisplay
            });
        // INC-21, SLM-13: the incident does not go through IncidentsController; its deadlines are set here, as at its creation.
        if (target is IncidentManagement.Incident inc)
        {
            inc.ResolutionDueAt = await IncidentManagement.IncidentSla.DueAsync(Db, inc);
            inc.ResponseDueAt = await IncidentManagement.IncidentSla.ResponseDueAsync(Db, inc);
        }
        Db.ItemLinks.Add(new ItemLink { FromType = LinkType, FromId = e.Id, ToType = dto.Target, ToId = target.Id, CreatedBy = Me });
        var from = e.Status;
        e.Status = "Cancelled";
        e.CancelReason = $"Requalified as {(dto.Target == "change" ? "changement" : "incident")} {target.Reference} : {reason}";
        if (e.CancelReason.Length > 2000) e.CancelReason = e.CancelReason[..2000];
        OnStatusChanged(e, from);
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        var n = Notify;
        n.ToCreator(e, LinkType, "Request requalified");
        if (dto.Target == "change") n.ToManagers(target, "change", "Change requested");
        await n.SaveAsync();
        return Ok(new { Request = View(e), Target = new { Type = dto.Target, target.Id, target.Reference } });
    }

    private async Task<(ServiceRequest? Request, IActionResult? Refusal)> OpenAsync(int id)
    {
        var e = await Db.ServiceRequests.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return (null, NotFound());
        await ScopeAsync();
        ActOn(e.PerimeterId);
        return (e, null);
    }

    /// <summary>REQ-24: fulfilment tasks of the request, in order.</summary>
    [HttpGet("{id:int}/tasks")]
    public async Task<IActionResult> Tasks(int id)
    {
        var (e, refusal) = await OpenAsync(id);
        if (e is null) return refusal!;
        return Ok(await Db.RequestTasks.AsNoTracking().Where(t => t.RequestId == id).OrderBy(t => t.Order).ThenBy(t => t.Id)
            .Select(t => RequestTaskView.From(t)).ToListAsync());
    }

    private static string? CheckTask(RequestTaskDto dto) =>
        string.IsNullOrWhiteSpace(dto.Title) ? "Name the task."
        : Allowed.Check("Task status", dto.Status, RequestTask.Statuses, optional: true);

    /// <summary>REQ-24: a task is added to a request being handled.</summary>
    [HttpPost("{id:int}/tasks")]
    public async Task<IActionResult> AddTask(int id, RequestTaskDto dto)
    {
        var (e, refusal) = await OpenAsync(id);
        if (e is null) return refusal!;
        if (e.Status is not ("Approved" or "In progress")) return BadRequest(new { message = "Tasks are added to an approved or in-progress request." });
        if (CheckTask(dto) is { } error) return BadRequest(new { message = error });
        var order = (await Db.RequestTasks.Where(t => t.RequestId == id).MaxAsync(t => (int?)t.Order) ?? 0) + 1;
        var task = new RequestTask
        {
            RequestId = id, Title = dto.Title.Trim(), Order = order, CreatedBy = Me, Status = dto.Status ?? RequestTask.ToDo,
            OwnerType = string.IsNullOrWhiteSpace(dto.OwnerId) ? null : dto.OwnerType ?? "User", OwnerId = string.IsNullOrWhiteSpace(dto.OwnerId) ? null : dto.OwnerId.Trim(),
            OwnerDisplayName = string.IsNullOrWhiteSpace(dto.OwnerId) ? null : dto.OwnerDisplayName ?? dto.OwnerId.Trim()
        };
        if (RequestTask.Finished.Contains(task.Status)) task.CompletedAt = DateTime.UtcNow;
        if (Lengths.Check(task) is { } length) return BadRequest(new { message = length });
        Db.RequestTasks.Add(task);
        await Db.SaveChangesAsync();
        return Ok(RequestTaskView.From(task));
    }

    /// <summary>REQ-24: progress of a task (status, owner, title), as long as the request is not fulfilled.</summary>
    [HttpPut("{id:int}/tasks/{taskId:int}")]
    public async Task<IActionResult> UpdateTask(int id, int taskId, RequestTaskDto dto)
    {
        var (e, refusal) = await OpenAsync(id);
        if (e is null) return refusal!;
        var task = await Db.RequestTasks.FirstOrDefaultAsync(t => t.Id == taskId && t.RequestId == id);
        if (task is null) return NotFound();
        if (ServiceRequest.Done.Contains(e.Status)) return BadRequest(new { message = $"Request {e.Status.ToLowerInvariant()}: its tasks no longer change." });
        if (CheckTask(dto) is { } error) return BadRequest(new { message = error });
        task.Title = dto.Title.Trim();
        (task.OwnerType, task.OwnerId, task.OwnerDisplayName) = string.IsNullOrWhiteSpace(dto.OwnerId) ? (null, null, null)
            : (dto.OwnerType ?? "User", dto.OwnerId.Trim(), dto.OwnerDisplayName ?? dto.OwnerId.Trim());
        var status = dto.Status ?? task.Status;
        task.CompletedAt = RequestTask.Finished.Contains(status) ? task.CompletedAt ?? DateTime.UtcNow : null;
        task.Status = status;
        if (Lengths.Check(task) is { } length) return BadRequest(new { message = length });
        await Db.SaveChangesAsync();
        return Ok(RequestTaskView.From(task));
    }

    /// <summary>Deleting a task added by mistake: manager (the model's tasks are cancelled).</summary>
    [HttpDelete("{id:int}/tasks/{taskId:int}")]
    public async Task<IActionResult> DeleteTask(int id, int taskId)
    {
        var (e, refusal) = await OpenAsync(id);
        if (e is null) return refusal!;
        if (!IsManager) return Forbid();
        var task = await Db.RequestTasks.FirstOrDefaultAsync(t => t.Id == taskId && t.RequestId == id);
        if (task is null) return NotFound();
        if (task.FromCatalog) return BadRequest(new { message = "A template task is not deleted: cancel it." });
        Db.RequestTasks.Remove(task);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>REQ-32: the requester (or the beneficiary) rates the closed request, from 1 to 5, with an optional comment.</summary>
    [HttpPost("{id:int}/satisfaction")]
    public async Task<IActionResult> Satisfaction(int id, SatisfactionDto dto)
    {
        var (e, refusal) = await OpenAsync(id);
        if (e is null) return refusal!;
        if (!string.Equals(e.CreatedBy, Me, StringComparison.OrdinalIgnoreCase) && !string.Equals(e.RequestedFor, Me, StringComparison.OrdinalIgnoreCase))
            return StatusCode(403, new { message = "The satisfaction survey is reserved for the requester and the beneficiary." });
        if (e.Status != "Closed") return BadRequest(new { message = "The satisfaction survey is filled in once the request is closed." });
        if (dto.Score is < 1 or > 5) return BadRequest(new { message = "Rate the request from 1 to 5." });
        (e.SatisfactionScore, e.SatisfactionComment, e.SatisfactionAt) = (dto.Score, string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(), DateTime.UtcNow);
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        return Ok(View(e));
    }
}

/// <summary>
/// REQ-11: a request fulfilled without a dispute for 5 working days is closed
/// automatically; the requester is told (and invited to the survey, REQ-32).
/// </summary>
public static class RequestAutoClose
{
    public static async Task<int> RunAsync(AppDbContext db, Notifier notify, DateTime now)
    {
        var due = (await db.ServiceRequests.Where(r => r.Status == "Fulfilled" && r.FulfilledAt != null).ToListAsync())
            .Where(r => now > Dates.AddBusinessDays(r.FulfilledAt!.Value, ServiceRequest.ContestBusinessDays)).ToList();
        foreach (var r in due)
        {
            (r.Status, r.ClosedAt, r.AutoClosed, r.UpdatedAt) = ("Closed", now, true, now);
            notify.ToCreator(r, "request", "Request closed automatically");
        }
        if (due.Count > 0) await db.SaveChangesAsync();
        return due.Count;
    }
}
