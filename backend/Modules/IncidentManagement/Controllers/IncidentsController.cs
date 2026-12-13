using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Itil;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Records;
using SAloha.Api.Core.Notifications;

namespace SAloha.Api.Modules.IncidentManagement;

[Route("api/incidents")]
public class IncidentsController(AppDbContext db) : RecordController<Incident, IncidentDto, IncidentView>(db)
{
    protected override IncidentView View(Incident e) =>
        _unresolvedChildren is { Count: > 0 } left ? IncidentView.From(e) with { UnresolvedChildren = left } : IncidentView.From(e);
    protected override string Code => "INC";
    protected override string LinkType => "incident";
    protected override string[] Statuses => Incident.Statuses;
    protected override IReadOnlyDictionary<string, string[]> Transitions => Incident.Transitions;
    // INC-10: closing a resolved incident is a decision of the manager of the perimeter.
    protected override bool RequiresManager(string status) => status == "Closed";

    /// <summary>F15, step 3: "Major" view of the register (<c>major=1</c>).</summary>
    protected override IQueryable<Incident> Filter(IQueryable<Incident> q) =>
        Request.Query["major"] == "1" ? q.Where(i => i.IsMajor) : q;

    /// <summary>Register sorted by priority (<c>sort=priority</c>: P1 first).</summary>
    protected override IOrderedQueryable<Incident>? SortBy(IQueryable<Incident> q, string key, bool descending) =>
        key != "priority" ? null : descending ? q.OrderByDescending(i => i.Priority) : q.OrderBy(i => i.Priority);

    /// <summary>F15, step 3: "SLA at risk" view (<c>sla=at-risk</c>): at risk or breached (INC-24).</summary>
    protected override Func<Incident, bool>? MemoryFilter()
    {
        if (Request.Query["sla"] != "at-risk") return null;
        var now = DateTime.UtcNow;
        return i => IncidentSla.State(i, now) is IncidentSla.AtRisk or IncidentSla.Breached;
    }

    protected override string? Apply(Incident e, IncidentDto dto, bool creating)
    {
        var error = Allowed.Check("Impact", dto.Impact, Priority.Impacts)
                    ?? Allowed.Check("Urgency", dto.Urgency, Priority.Urgencies)
                    ?? Allowed.Check("Resolution code", dto.ResolutionCode, Incident.ResolutionCodes, optional: true)
                    ?? Allowed.Check("Hold reason", dto.OnHoldReason, Incident.OnHoldReasons, optional: true)
                    ?? Allowed.Check("Channel", dto.Channel, Incident.Channels, optional: true);
        if (error is not null) return error;

        // INC-13: only a manager declares or withdraws the major status.
        if (creating && dto.IsMajor && !IsManager)
            return "Only a manager can declare a major incident.";
        if (!creating && dto.IsMajor != e.IsMajor && !IsManager)
            return "Only a manager can declare or withdraw the major status of an incident.";

        e.Impact = dto.Impact!; e.Urgency = dto.Urgency!;
        _becameMajor = dto.IsMajor && (creating || !e.IsMajor);
        e.IsMajor = dto.IsMajor;
        // INC-13: a major incident always has priority P1.
        e.Priority = e.IsMajor ? "P1" : Priority.Compute(e.Impact, e.Urgency);

        // INC-13: a major incident has a person as owner (not a group), named by a manager;
        // the other fields stay editable by everyone.
        if (e.IsMajor && e.OwnerType == "Group")
            return "A major incident must have a manager as owner (not a group).";
        if (e.IsMajor && !IsManager && e.OwnerId != OriginalOwner(e, creating))
            return "Only a manager appoints the owner of a major incident.";

        // INC-40: any role marks a security incident; when not given, the mark stays.
        if (dto.IsSecurity is { } security)
        {
            if (!security && e.IsSecurity && e.QualifiedAt is not null)
                return "Incident qualified for regulatory notifications: it remains a security incident.";
            e.IsSecurity = security;
        }
        e.Category = dto.Category ?? "";
        // The record only sends the catalogue service: without it or a label in the body, the
        // recorded label outside the catalogue (SLM-10) is kept. The label of a catalogue service
        // that is removed goes with it.
        if (dto.AffectedService is not null || dto.ServiceId is not null || e.ServiceId is not null) e.AffectedService = dto.AffectedService ?? "";
        e.ServiceId = dto.ServiceId;
        e.Resolution = dto.Resolution;
        e.ResolutionCode = string.IsNullOrEmpty(dto.ResolutionCode) ? null : dto.ResolutionCode;
        e.ReopenReason = string.IsNullOrWhiteSpace(dto.ReopenReason) ? null : dto.ReopenReason.Trim();
        e.OnHoldReason = string.IsNullOrEmpty(dto.OnHoldReason) ? null : dto.OnHoldReason;
        // INC-27: observed start, never later than the report.
        e.OccurredAt = Dates.Utc(dto.OccurredAt);
        if (e.OccurredAt > (creating ? DateTime.UtcNow : e.CreatedAt).AddMinutes(5))
            return "The observed start cannot be later than the incident's report.";
        // INC-23: a change of owner rules out resolution at first contact.
        if (!creating && e.OwnerId != OriginalOwner(e, creating)) e.OwnerChanged = true;
        // INC-04, INC-05: channel and affected user; INC-17: escalation to another group with a reason.
        e.Channel = string.IsNullOrEmpty(dto.Channel) ? null : dto.Channel;
        var caller = string.IsNullOrWhiteSpace(dto.CallerId) ? null : dto.CallerId.Trim();
        (e.CallerId, e.CallerDisplayName) = (caller, caller is null ? null : dto.CallerDisplayName ?? caller);
        var reason = string.IsNullOrWhiteSpace(dto.EscalationReason) ? null : dto.EscalationReason.Trim();
        if (!creating && e.OwnerType == "Group" && e.OwnerId != OriginalOwner(e, creating))
        {
            if (reason is null || reason == Db.Entry(e).Property(x => x.EscalationReason).OriginalValue)
                return "Give a reason for escalating to another group: the reason is traced in the history.";
        }
        e.EscalationReason = reason;
        return null;
    }

    // SLM-10, INC-20: service of the catalogue (checked here, copied before writing).
    // ADM-51: category taken from the practice's list; SLM-10: service of the catalogue.
    protected override async Task<string?> ValidateAsync(Incident e)
    {
        var before = Db.Entry(e).State is Microsoft.EntityFrameworkCore.EntityState.Detached or Microsoft.EntityFrameworkCore.EntityState.Added ? null : Db.Entry(e).Property(x => x.Category).OriginalValue;
        var (error, value) = await Core.Itil.Category.CheckAsync(Db, "incident", e.Category, before);
        e.Category = value;
        return error ?? await ServiceCatalog.ResolveAsync(Db, e) ?? await MajorOwnerAsync(e);
    }

    /// <summary>
    /// INC-13: the owner of a major incident is a manager of the incident's perimeter (role per
    /// perimeter, PER-03; Admin everywhere). Checked when they are named or when the incident
    /// becomes major. Directory unreachable: the naming goes through (traced in the log) so as
    /// not to block the handling of a crisis.
    /// </summary>
    private async Task<string?> MajorOwnerAsync(Incident e)
    {
        if (!e.IsMajor || e.OwnerType != "User" || string.IsNullOrWhiteSpace(e.OwnerId)) return null;
        var creating = e.Id == 0;
        var entry = Db.Entry(e);
        if (!creating && entry.Property(x => x.IsMajor).OriginalValue && OriginalOwner(e, false) == e.OwnerId) return null;
        var directory = HttpContext.RequestServices.GetRequiredService<SAloha.Api.Core.Auth.IUserDirectory>();
        bool? manager;
        try { manager = await SAloha.Api.Core.Perimeters.PerimeterAccess.IsManagerAsync(Db, directory, e.OwnerId, e.PerimeterId); }
        catch (Exception ex)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<IncidentsController>>()
                .LogWarning(ex, "Directory unreachable: role of the owner {Owner} of the major incident not checked", e.OwnerId.Replace("\n", ""));
            return null;
        }
        return manager == true ? null
            : $"The owner of a major incident must be a manager of the incident's perimeter: {e.OwnerDisplayName ?? e.OwnerId} is not.";
    }

    /// <summary>Owner before the update (none at creation).</summary>
    private string? OriginalOwner(Incident e, bool creating) =>
        creating ? null : Db.Entry(e).Property(x => x.OwnerId).OriginalValue;

    protected override async Task<string?> CheckStatusAsync(Incident e, string status)
    {
        // INC-07: putting on hold needs a reason (closed reason); checked on entering On hold, so that
        // an incident already on hold before the rule stays editable.
        if (status == "On hold" && e.Status != "On hold" && e.OnHoldReason is null)
            return $"Choose the reason for the hold: {string.Join(", ", Incident.OnHoldReasons)}.";

        // INC-13 (decision of 2026-10-26): a major incident is declared without an owner, but only
        // leaves "New" with a manager as owner (checked when they are named).
        if (e.IsMajor && e.Status == "New" && status != "New" && string.IsNullOrWhiteSpace(e.OwnerId))
            return "Major incident: appoint a manager as owner before moving it out of “New”.";

        // INC-06: taking ownership requires an owner, user or group.
        if (status == "In progress" && string.IsNullOrWhiteSpace(e.OwnerId))
            return "Appoint an owner (user or group) to take the incident on.";

        // INC-11: reopening a Resolved incident within 10 working days, with a reason.
        if (e.Status == "Resolved" && status == "In progress")
        {
            if (e.ResolvedAt is not null && DateTime.UtcNow > Dates.AddBusinessDays(e.ResolvedAt.Value, Incident.ReopenBusinessDays))
                return $"Reopening period exceeded ({Incident.ReopenBusinessDays} working days). Create a new incident and link it to this one.";
            if (string.IsNullOrWhiteSpace(e.ReopenReason))
                return "Give a reason for reopening the incident.";
        }

        if (!Incident.Done.Contains(status)) return null;
        // INC-43: a cyber incident is only closed with notifications closed or not required.
        if (status == "Closed" && e.IsSecurity)
        {
            var open = await Db.RegulatoryNotifications.AsNoTracking()
                .Where(d => d.IncidentId == e.Id && !RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status))
                .Select(d => d.Reference).ToListAsync();
            if (open.Count > 0)
                return $"Regulatory notifications in progress ({string.Join(", ", open)}): close them or declare them not required before closing the incident.";
        }
        if (string.IsNullOrWhiteSpace(e.Resolution))
            return "Describe the resolution before resolving or closing the incident.";
        // INC-15: a major incident is resolved linked to a problem (the review is conducted there).
        if (status == "Resolved" && e.Status != "Resolved" && e.IsMajor && !await ItemLinks.IsLinkedToAsync(Db, "incident", e.Id, "problem"))
            return "Major incident: link it to a problem (existing, or “Open a linked problem”) before resolving it: the major incident review is conducted there.";
        // INC-08: resolution code; a duplicate is linked to the incident kept.
        if (e.ResolutionCode is null)
            return $"Choose a resolution code: {string.Join(", ", Incident.ResolutionCodes)}.";
        if (e.ResolutionCode == "Duplicate" && !await ItemLinks.IsLinkedToAsync(Db, "incident", e.Id, "incident"))
            return "A duplicate must be linked to the incident kept (Links tab).";
        return null;
    }

    /// <summary>INC-21: due date computed again at creation and when the priority or the service changes.</summary>
    protected override async Task BeforeSaveAsync(Incident e, bool creating)
    {
        await ServiceCatalog.ResolveAsync(Db, e);   // SLM-10, INC-20
        if (creating) e.Category = (await Core.Itil.Category.CheckAsync(Db, "incident", e.Category, null)).Value;   // ADM-51
        var entry = Db.Entry(e);
        // INC-22: the SLA clock stops On hold; on resuming, the time on hold (in service hours)
        // extends the deadlines. The reason only applies during the hold (INC-07).
        var from = creating ? null : entry.Property(x => x.Status).OriginalValue;
        var resumed = false;
        if (e.Status == "On hold" && from != "On hold") e.OnHoldSince = DateTime.UtcNow;
        else if (from == "On hold" && e.Status != "On hold")
        {
            if (e.OnHoldSince is { } since)
            {
                var held = (await IncidentSla.CalendarAsync(Db, e.ServiceId)).Between(since, DateTime.UtcNow);
                e.HeldMinutes += (int)Math.Round(held.TotalMinutes);
            }
            e.OnHoldSince = null; resumed = true;
        }
        if (e.Status != "On hold") e.OnHoldReason = null;
        if (!creating && e.Status == "Resolved" && from is not null && !Incident.Done.Contains(from)) await ResolveChildrenAsync(e);
        if (!creating && entry.Property(x => x.PerimeterId).IsModified)
        {
            // INC-16 (decision of 2026-11-10): a resolved or closed child no longer detaches; it follows
            // the moved parent, in the same save. Loaded and tracked: the audit log traces its change of
            // perimeter. A link inherited towards a third perimeter holds the parent back
            // (CheckMoveAsync): that case does not happen here.
            var from0 = entry.Property(x => x.PerimeterId).OriginalValue;
            var followers = await Db.Incidents.Where(c => c.ParentId == e.Id && c.PerimeterId == from0 && Incident.Done.Contains(c.Status)).ToListAsync();
            foreach (var child in followers) child.PerimeterId = e.PerimeterId;
            var children = followers.Select(c => c.Id).ToList();
            // SOC-23: those of the incident itself follow in the base; here, those of the children.
            foreach (var n in await Db.Notifications.Where(n => n.TargetType == LinkType && children.Contains(n.TargetId)).ToListAsync())
                n.PerimeterId = e.PerimeterId;
            // PER-07, DRG-01: reading notifications filters on the perimeter copied into each one;
            // it follows the moved incident (and its finished children), in the same save.
            var declarations = await Db.RegulatoryNotifications.Where(d => d.IncidentId == e.Id || children.Contains(d.IncidentId)).ToListAsync();
            foreach (var declaration in declarations) declaration.PerimeterId = e.PerimeterId;
            // SOC-23: their alerts (creation, DRG-13 reminders) also carry a copy of the perimeter,
            // read by the bell and the emails; they follow like those of the incident.
            var ids = declarations.Select(d => d.Id).ToList();
            foreach (var n in await Db.Notifications.Where(n => n.TargetType == "notification" && ids.Contains(n.TargetId)).ToListAsync())
                n.PerimeterId = e.PerimeterId;
        }
        if (creating || resumed || entry.Property(x => x.Priority).IsModified || entry.Property(x => x.AffectedService).IsModified
            || entry.Property(x => x.ServiceId).IsModified || e.ResolutionDueAt is null)
        {
            e.ResolutionDueAt = await IncidentSla.DueAsync(Db, e);
            e.ResponseDueAt = await IncidentSla.ResponseDueAsync(Db, e);
        }
    }

    /// <summary>
    /// INC-16: resolving the parent resolves its open children with the same resolution and the same
    /// code; a child's hold ends (its time counts as on a resume, INC-22). The audit log traces each
    /// child; reporter and affected user are notified. A major child without a linked problem stays
    /// open (INC-15 without exception, decision of 2026-10-26); the response lists it with the reason.
    /// Likewise, a parent resolved as *Duplicate* leaves its children open: a duplicate is linked to
    /// the incident kept (INC-08), which the cascade cannot do (decision of 2026-11-09, #245).
    /// Only the children of the parent's perimeter follow: attaching requires the same perimeter, but
    /// a change of perimeter (PER-07) keeps the link (PER-05, PER-06).
    /// </summary>
    private async Task ResolveChildrenAsync(Incident parent)
    {
        var now = DateTime.UtcNow;
        foreach (var child in await Db.Incidents.Where(c => c.ParentId == parent.Id && c.PerimeterId == parent.PerimeterId
                     && !Incident.Done.Contains(c.Status)).ToListAsync())
        {
            if (parent.ResolutionCode == "Duplicate")
            {
                _unresolvedChildren.Add(new(child.Reference, "Parent resolved as a duplicate (INC-08): link the child to the incident kept, then resolve it, or detach it."));
                continue;
            }
            if (child.IsMajor && !await ItemLinks.IsLinkedToAsync(Db, "incident", child.Id, "problem"))
            {
                _unresolvedChildren.Add(new(child.Reference, "Major incident without a linked problem (INC-15): link it to a problem, then resolve it."));
                continue;
            }
            // INC-13: the cascade does not take out of "New" a major incident without an owner.
            if (child.IsMajor && child.Status == "New" && string.IsNullOrWhiteSpace(child.OwnerId))
            {
                _unresolvedChildren.Add(new(child.Reference, "Major incident without an owner (INC-13): appoint a manager as owner, then resolve it."));
                continue;
            }
            if (child.Status == "On hold" && child.OnHoldSince is { } since)
                child.HeldMinutes += (int)Math.Round((await IncidentSla.CalendarAsync(Db, child.ServiceId)).Between(since, now).TotalMinutes);
            var from = child.Status;
            (child.Status, child.Resolution, child.ResolutionCode) = ("Resolved", parent.Resolution, parent.ResolutionCode);
            (child.OnHoldSince, child.OnHoldReason, child.UpdatedAt) = (null, null, now);
            OnStatusChanged(child, from);
            Notify.ToCreator(child, LinkType, "Incident resolved");
            Notify.ToUser(child, LinkType, child.CallerId, "Incident resolved");
        }
    }

    private bool _becameMajor;

    /// <summary>INC-16: children that the parent's resolution left open.</summary>
    private readonly List<UnresolvedChildView> _unresolvedChildren = [];

    // INC-25: major incident declared → managers; resolution → reporter.
    protected override void OnNotify(Incident e, string? from, Notifier n)
    {
        if (_becameMajor) n.ToManagers(e, LinkType, "Major incident declared");
        // INC-05: the affected user receives the public notifications, like the reporter.
        if (from is not null && e.Status == "Resolved") { n.ToCreator(e, LinkType, "Incident resolved"); n.ToUser(e, LinkType, e.CallerId, "Incident resolved"); }
    }

    protected override void OnStatusChanged(Incident e, string from)
    {
        // INC-23: set at the first resolution; a reopening cancels it.
        if (Incident.Done.Contains(e.Status) && !Incident.Done.Contains(from))
            e.FirstContactResolution = e.FirstContactResolution ?? (e.FirstResponseAt is null && !e.OwnerChanged && e.ReopenCount == 0);
        if (from == "Resolved" && e.Status == "In progress") e.FirstContactResolution = false;
        // INC-11: reopening a resolved incident increments ReopenCount; the reason is cleared at
        // the next resolution (the history keeps it), so that a new reopening requires a new
        // one.
        if (from == "Resolved" && e.Status == "In progress")
            e.ReopenCount++;
        if (e.Status == "Resolved") e.ReopenReason = null;

        // Reopened, an incident is no longer resolved: its dates are cleared so as not to
        // distort the MTTR (same rule as problems, M4).
        e.ResolvedAt = Incident.Done.Contains(e.Status) ? e.ResolvedAt ?? DateTime.UtcNow : null;
        // First response: set once, never cleared (response time, INC-21).
        if (e.Status == "In progress") e.FirstResponseAt ??= DateTime.UtcNow;
        e.ClosedAt = e.Status == "Closed" ? DateTime.UtcNow : null;
    }

    /// <summary>INC-16: parent and children of an incident (visible children only).</summary>
    /// <summary>
    /// TRI-07: the probable outage of this incident, for the banner of its record: number of open incidents of the
    /// group, since when, what links them, those the user sees, the proposed parent (the oldest, or its parent if it
    /// has one, INC-16) and whether the user can declare it major (manager, INC-13).
    /// With triage switched off, the route does not exist (OPT-04); an invisible incident answers 404.
    /// </summary>
    [HttpGet("{id:int}/triage")]
    [Core.Features.RequiresFeature(Core.Features.FeatureCatalog.AssistedTriage)]
    public async Task<IActionResult> Triage(int id)
    {
        var e = await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        ActOn(e.PerimeterId);
        var outage = await Db.ProbableOutages.AsNoTracking().Include(o => o.Members)
            .Where(o => o.ClosedAt == null && o.Members.Any(m => m.IncidentId == id)).OrderBy(o => o.Id).FirstOrDefaultAsync();
        var ids = outage?.Members.Select(m => m.IncidentId).ToList() ?? [];
        var members = await Db.Incidents.AsNoTracking().Where(i => ids.Contains(i.Id) && InternalOutagesController.Open.Contains(i.Status))
            .OrderBy(i => i.CreatedAt).ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.Reference, i.Title, i.Status, i.CreatedAt, i.ParentId, i.PerimeterId }).ToListAsync();
        if (outage is null || members.Count < ProbableOutage.MinMembers) return Ok(new { Outage = (object?)null });

        var scope = await ScopeAsync();
        var parentId = members[0].ParentId ?? members[0].Id;
        var parent = await Db.Incidents.AsNoTracking().Where(i => i.Id == parentId)
            .Select(i => new { i.Id, i.Reference, i.Title, i.IsMajor, i.PerimeterId }).FirstOrDefaultAsync();
        var service = outage.ServiceId is { } serviceId
            ? await Db.Services.AsNoTracking().Where(s => s.Id == serviceId).Select(s => new { s.Id, s.Reference, s.Title }).FirstOrDefaultAsync()
            : null;
        return Ok(new
        {
            Outage = new
            {
                outage.Id, Since = members[0].CreatedAt, Count = members.Count, outage.Basis, Service = service, outage.Reasons,
                Members = members.Where(m => scope.Sees(m.PerimeterId)).Select(m => new { m.Id, m.Reference, m.Title, m.Status, m.ParentId }).ToList(),
                Parent = parent is not null && scope.Sees(parent.PerimeterId) ? new { parent.Id, parent.Reference, parent.Title, parent.IsMajor } : null,
                CanDeclareMajor = IsManager && parent is { IsMajor: false },
            },
        });
    }

    [HttpGet("{id:int}/family")]
    public async Task<IActionResult> Family(int id)
    {
        var e = await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        IncidentRelative Of(Incident i) => new(i.Id, i.Reference, i.Title, i.Status, i.Priority);
        var parent = e.ParentId is int pid ? await Db.Incidents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pid) : null;
        var children = new List<IncidentRelative>();
        foreach (var c in await Db.Incidents.AsNoTracking().Where(x => x.ParentId == id).OrderBy(x => x.CreatedAt).ToListAsync())
            if (await VisibleAsync(c)) children.Add(Of(c));
        return Ok(new { Parent = parent is not null && await VisibleAsync(parent) ? Of(parent) : null, Children = children });
    }

    /// <summary>
    /// PER-07, INC-16 (maintainer's decisions of 2026-11-04, 2026-11-09 and 2026-11-10): a child does
    /// not leave its parent's perimeter, nor a parent that of its open children; detach first (an
    /// attached child does not move on its own). A resolved or closed child no longer detaches: it does
    /// not hold the parent back, it follows it (<see cref="BeforeSaveAsync"/>); one from a third
    /// perimeter (inherited link) holds it back (decision of 2026-11-18).
    /// </summary>
    protected override async Task<string?> CheckMoveAsync(Incident e, int to)
    {
        if (e.ParentId is int pid)
        {
            var parent = await Db.Incidents.AsNoTracking().Where(x => x.Id == pid).Select(x => new { x.Reference, x.PerimeterId }).FirstOrDefaultAsync();
            if (parent is not null && parent.PerimeterId != to)
                return $"Attached to {parent.Reference}, in another perimeter: first detach the incident from its parent to move it.";
        }
        // The number only: the references of children of another perimeter are not necessarily visible (PER-05).
        var children = await Db.Incidents.CountAsync(x => x.ParentId == e.Id && x.PerimeterId != to && !Incident.Done.Contains(x.Status));
        if (children > 0)
            return $"{e.Reference} has {children} open child incident(s) that would stay in another perimeter: detach them first to move the parent (resolved or closed children follow it).";
        // Maintainer's decision of 2026-11-18 (PR #308): a finished child of a third perimeter
        // (link inherited from before PER-07) no longer detaches and does not follow; it holds the parent back, as before.
        var legacy = await Db.Incidents.CountAsync(x => x.ParentId == e.Id && x.PerimeterId != to && x.PerimeterId != e.PerimeterId);
        return legacy == 0 ? null
            : $"{e.Reference} has {legacy} resolved or closed child incident(s) in another perimeter, attached before rule PER-07: the parent cannot change perimeter.";
    }

    /// <summary>
    /// INC-16: attaching an incident to a parent (same outage), through its reference, or detaching it.
    /// One level only: the parent has no parent, the child has no children; same perimeter; neither
    /// itself nor a closed incident; a resolved or closed incident no longer changes parent.
    /// </summary>
    [HttpPut("{id:int}/parent")]
    public async Task<IActionResult> SetParent(int id, IncidentParentDto dto)
    {
        var e = await Db.Incidents.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        await ScopeAsync();
        ActOn(e.PerimeterId);
        if (Incident.Done.Contains(e.Status)) return BadRequest(new { message = "Incident resolved or closed: its attachment no longer changes." });
        var before = e.ParentId;
        var reference = dto.ParentReference?.Trim();
        string? now = null;
        if (string.IsNullOrEmpty(reference)) e.ParentId = null;
        else
        {
            var parent = await Db.Incidents.FirstOrDefaultAsync(x => x.Reference.ToLower() == reference.ToLower());
            var error = parent is null || !await VisibleAsync(parent) ? (string?)$"Incident {reference} not found."
                : parent.Id == e.Id ? "An incident cannot be its own parent."
                : parent.PerimeterId != e.PerimeterId ? "The parent must be in the same perimeter as the incident."
                : parent.Status == "Closed" ? "The parent is closed: attach to an open incident."
                : parent.ParentId is not null ? $"{parent.Reference} is itself attached to a parent: attach to the latter."
                : await Db.Incidents.AnyAsync(x => x.ParentId == e.Id) ? "This incident has children: it cannot be attached to a parent."
                : null;
            if (error is not null) return BadRequest(new { message = error });
            e.ParentId = parent!.Id;
            now = parent.Reference;
        }
        // SOC-20: the automatic audit ignores identifiers; the attachment is traced here, through the references (RED-05 reads its date there).
        if (e.ParentId != before)
            Db.AuditEntries.Add(new AuditEntry
            {
                EntityType = "incident", EntityId = e.Id, Reference = e.Reference, Action = AuditEntry.Modification, Field = Incident.ParentField,
                OldValue = before is int old ? await Db.Incidents.Where(x => x.Id == old).Select(x => x.Reference).FirstOrDefaultAsync() : null,
                NewValue = now, Author = Me, AuthorDisplayName = MyDisplay, Origin = AuditOrigin.Current,
            });
        e.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        return Ok(View(e));
    }

    /// <summary>
    /// INC-41, INC-42: regulatory qualification of a cyber incident by a manager. Each regime
    /// kept (NIS 2 if significant, GDPR if a data breach) receives a notification To declare
    /// linked to the incident; "no" on a regime requires a reason.
    /// INC-44: a significant incident under NIS 2 is proposed as a major incident.
    /// </summary>
    [HttpPost("{id:int}/qualification")]
    public async Task<IActionResult> Qualify(int id, IncidentQualificationDto dto)
    {
        var e = await Db.Incidents.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null || !await VisibleAsync(e)) return NotFound();
        await ScopeAsync();
        ActOn(e.PerimeterId);
        if (!IsManager) return Forbid();
        if (!e.IsSecurity) return BadRequest(new { message = "First mark the incident as a security (cyber) incident." });
        if (!dto.Nis2Important && string.IsNullOrWhiteSpace(dto.Nis2Reason))
            return BadRequest(new { message = "Give a reason why the incident is not significant within the meaning of NIS 2." });
        if (!dto.PersonalDataBreach && string.IsNullOrWhiteSpace(dto.PersonalDataBreachReason))
            return BadRequest(new { message = "Give a reason why the incident is not a personal data breach." });
        var awareAt = Dates.Utc(dto.AwareAt) ?? e.CreatedAt;
        if (awareAt > DateTime.UtcNow.AddMinutes(5)) return BadRequest(new { message = "Awareness cannot be in the future." });

        (e.Nis2Important, e.Nis2Reason) = (dto.Nis2Important, dto.Nis2Reason?.Trim());
        (e.PersonalDataBreach, e.PersonalDataBreachReason) = (dto.PersonalDataBreach, dto.PersonalDataBreachReason?.Trim());
        (e.QualifiedAt, e.QualifiedBy) = (DateTime.UtcNow, MyDisplay);
        await Db.SaveChangesAsync();

        var regimes = new List<string>();
        if (dto.Nis2Important) regimes.Add(RegulatoryNotifications.RegulatoryNotification.Nis2);
        if (dto.PersonalDataBreach) regimes.Add(RegulatoryNotifications.RegulatoryNotification.Gdpr);
        var existing = await Db.RegulatoryNotifications.Where(d => d.IncidentId == id).Select(d => d.Regime).ToListAsync();
        var created = new List<string>();
        foreach (var regime in regimes.Except(existing))
        {
            var declaration = await References.CreateAsync(Db, "DRG", () =>
            {
                var d = new RegulatoryNotifications.RegulatoryNotification
                {
                    PerimeterId = e.PerimeterId, IncidentId = id, Regime = regime,
                    Authority = RegulatoryNotifications.RegulatoryNotification.AuthorityOf(regime), AwareAt = awareAt,
                    Title = $"{regime} — {e.Reference} {e.Title}", Status = RegulatoryNotifications.RegulatoryNotification.ToDeclare,
                    OwnerType = "User", OwnerId = Me, OwnerDisplayName = MyDisplay, CreatedBy = Me, CreatedByDisplayName = MyDisplay
                };
                d.ComputeDueDates();
                return d;
            });
            Db.ItemLinks.Add(new ItemLink { FromType = "notification", FromId = declaration.Id, ToType = "incident", ToId = id, CreatedBy = Me });
            Notify.ToManagers(declaration, "notification", "Regulatory notification created");   // DRG-13
            created.Add(declaration.Reference);
        }
        await Db.SaveChangesAsync();
        await Notify.SaveAsync();
        return Ok(new { Incident = View(e), Created = created, ProposeMajor = dto.Nis2Important && !e.IsMajor });
    }
}

/// <summary>
/// INC-10 (decision of 2026-11-24, #335): a resolved incident without a reopening is closed automatically at
/// the end of the reopening window of INC-11, so as never to cut it short; the reporter and the affected user
/// are told. The conditions of a manual closure hold: resolution described and coded (INC-08) and, for a cyber
/// incident, no regulatory notification in progress (INC-43).
/// </summary>
public static class IncidentAutoClose
{
    public static async Task<int> RunAsync(AppDbContext db, Notifier notify, DateTime now)
    {
        var due = (await db.Incidents.Where(i => i.Status == "Resolved" && i.ResolvedAt != null && i.ResolutionCode != null).ToListAsync())
            .Where(i => !string.IsNullOrWhiteSpace(i.Resolution)
                        && now > Dates.AddBusinessDays(i.ResolvedAt!.Value, Incident.ReopenBusinessDays)).ToList();
        var security = due.Where(i => i.IsSecurity).Select(i => i.Id).ToList();
        HashSet<int> declared = security.Count == 0 ? [] : (await db.RegulatoryNotifications.AsNoTracking()
                .Where(d => security.Contains(d.IncidentId) && !RegulatoryNotifications.RegulatoryNotification.Done.Contains(d.Status))
                .Select(d => d.IncidentId).ToListAsync()).ToHashSet();
        var closed = 0;
        foreach (var i in due.Where(i => !declared.Contains(i.Id)))
        {
            (i.Status, i.ClosedAt, i.UpdatedAt) = ("Closed", now, now);
            notify.ToCreator(i, "incident", "Incident closed automatically");
            notify.ToUser(i, "incident", i.CallerId, "Incident closed automatically");
            closed++;
        }
        if (closed > 0) await db.SaveChangesAsync();
        return closed;
    }
}
