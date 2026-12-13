using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Itil;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Records;
using SAloha.Api.Core.Notifications;

namespace SAloha.Api.Modules.ProblemManagement;

/// <summary>
/// Problems on the common base of the practices (<see cref="RecordController{T,TDto}"/>):
/// reference, transitions (SOC-05), forced transition, perimeters (PER-03 to PER-07),
/// AD owner = problem manager (PRB-21). Any user reports a problem; qualifying it
/// (status, root cause, workaround…) is a decision of a manager of the perimeter.
/// </summary>
[Route("api/problems")]
public class ProblemsController(AppDbContext db) : RecordController<Problem, ProblemDto, ProblemView>(db)
{
    protected override ProblemView View(Problem e) => ProblemView.From(e);
    protected override string Code => "PRB";
    protected override string LinkType => "problem";
    protected override string[] Statuses => ProblemManagement.Problem.Statuses;
    /// <summary>Register sorted by priority (<c>sort=priority</c>: P1 first).</summary>
    protected override IOrderedQueryable<Problem>? SortBy(IQueryable<Problem> q, string key, bool descending) =>
        key != "priority" ? null : descending ? q.OrderByDescending(p => p.Priority) : q.OrderBy(p => p.Priority);
    protected override IReadOnlyDictionary<string, string[]> Transitions => ProblemManagement.Problem.Transitions;

    // Qualifying a problem: manager of the perimeter (table of rights, PER-06).
    protected override bool CanEdit(Problem e) => IsManager;

    protected override string? Apply(Problem e, ProblemDto dto, bool creating)
    {
        // Impact and urgency: closed values (PRB-02, #28); closed closure code (PRB-13).
        var error = Allowed.Check("Impact", dto.Impact, Priority.Impacts)
                    ?? Allowed.Check("Urgency", dto.Urgency, Priority.Urgencies)
                    ?? Allowed.Check("Closure code", dto.ClosureCode, ProblemRules.ClosureCodes, optional: true)
                    ?? Allowed.Check("Source", dto.Source, ProblemManagement.Problem.Sources, optional: true);
        if (error is not null) return error;
        e.Impact = dto.Impact; e.Urgency = dto.Urgency;
        e.Priority = Priority.Compute(dto.Impact, dto.Urgency);
        e.Category = dto.Category ?? ""; e.AffectedService = dto.AffectedService ?? ""; e.ServiceId = dto.ServiceId;
        // PRB-20: source of the problem, reactive by default.
        if (dto.Source is not null) e.Source = dto.Source;
        // Reporting does not qualify: workaround, cause and closure come afterwards.
        if (creating) return null;
        // PRB-21: without a named manager, the manager who qualifies becomes it.
        if (string.IsNullOrWhiteSpace(e.OwnerId) && IsManager)
        {
            e.OwnerType = "User"; e.OwnerId = Me; e.OwnerDisplayName = MyDisplay;
        }
        e.KnownErrorWorkaround = dto.KnownErrorWorkaround;
        e.RootCause = dto.RootCause;
        e.ClosureCode = string.IsNullOrEmpty(dto.ClosureCode) ? null : dto.ClosureCode;
        e.ReopenReason = string.IsNullOrWhiteSpace(dto.ReopenReason) ? null : dto.ReopenReason.Trim();
        return null;
    }

    /// <summary>
    /// Conditions of the target status (PRB-11 to PRB-13), checked at each
    /// save (SOC-06). The absence of an open action (PRB-12) is checked
    /// on moving to Resolved: the actions live their own life afterwards.
    /// </summary>
    protected override async Task<string?> CheckStatusAsync(Problem p, string target)
    {
        var changing = target != p.Status;
        // PRB-10: reopening a resolved or closed problem requires a reason.
        if (changing && target == "Under analysis" && p.Status is "Resolved" or "Closed" && string.IsNullOrWhiteSpace(p.ReopenReason))
            return "Give a reason for reopening the problem.";
        // PRB-20: a reactive problem leaves New linked to at least one incident (except on closure).
        if (changing && p.Status == "New" && target != "Closed" && p.Source == "Reactive"
            && (p.Id == 0 || !await ItemLinks.IsLinkedToAsync(Db, "problem", p.Id, "incident")))
            return "Reactive problem: link it to at least one incident (Links tab) before analysing it, or declare it proactive.";
        switch (target)
        {
            case "Known error" when string.IsNullOrWhiteSpace(p.KnownErrorWorkaround):
                return "Document the workaround: a known error always has one.";
            case "Resolved":
                if (string.IsNullOrWhiteSpace(p.RootCause)) return "Fill in the validated root cause to resolve the problem.";
                if (!changing) return null;
                var actions = await Db.Actions.Where(a => a.ProblemId == p.Id).Select(a => a.Status).ToListAsync();
                if (actions.Any(s => ProblemRules.OpenActionStatuses.Contains(s)))
                    return "Corrective actions are still open: complete or cancel them before resolving.";
                if (p.Status == "Known error" && !actions.Contains("Done"))
                    return "A known error is resolved by at least one completed corrective action.";
                return null;
            case "Closed":
                var allowed = changing ? ProblemRules.ClosureCodesFrom(p.Status) : ProblemRules.ClosureCodes;
                if (p.ClosureCode is null || !allowed.Contains(p.ClosureCode))
                    return $"Choose a closure code: {string.Join(", ", allowed)}.";
                if (p.ClosureCode == "Duplicate" && !await ItemLinks.IsLinkedToAsync(Db, "problem", p.Id, "problem"))
                    return "A duplicate must be linked to the problem kept (Links tab).";
                return null;
            default:
                return null;
        }
    }

    // SLM-10: service of the catalogue (checked here, copied onto the record just before writing).
    // ADM-51: category taken from the practice's list; SLM-10: service of the catalogue.
    protected override async Task<string?> ValidateAsync(Problem e)
    {
        var before = Db.Entry(e).State is Microsoft.EntityFrameworkCore.EntityState.Detached or Microsoft.EntityFrameworkCore.EntityState.Added ? null : Db.Entry(e).Property(x => x.Category).OriginalValue;
        var (error, value) = await Core.Itil.Category.CheckAsync(Db, "problem", e.Category, before);
        e.Category = value;
        return error ?? await ServiceCatalog.ResolveAsync(Db, e);
    }
    protected override async Task BeforeSaveAsync(Problem e, bool creating)
    {
        await ServiceCatalog.ResolveAsync(Db, e);
        // ADM-51: creation validates a copy; the exact name from the list is taken over here.
        if (creating) e.Category = (await Core.Itil.Category.CheckAsync(Db, "problem", e.Category, null)).Value;
    }

    // PRB-31: problem qualified or closed → reporter.
    protected override void OnNotify(Problem p, string? from, Notifier n)
    {
        if (from == "New" && p.Status != "Closed") n.ToCreator(p, LinkType, "Problem qualified");
        if (from is not null && from != "" && p.Status == "Closed") n.ToCreator(p, LinkType, "Problem closed");
    }

    protected override void OnStatusChanged(Problem p, string from)
    {
        // Reopened, a problem is no longer closed: keeping ClosedAt made it
        // count as resolved in the MTTR (M4, review of 2026-10-06).
        p.ClosedAt = p.Status == "Closed" ? DateTime.UtcNow : null;
        // PRB-14: ResolvedAt set on entering Resolved, cleared on going back to analysis.
        if (p.Status == "Resolved") p.ResolvedAt = DateTime.UtcNow;
        else if (p.Status == "Under analysis") p.ResolvedAt = null;
        // A reopening clears the closure code.
        if (from == "Closed") p.ClosureCode = null;
        // PRB-10: the reason applies to the current reopening; cleared at the next resolution or
        // closure (the history keeps it), a new reopening requires one.
        if (p.Status is "Resolved" or "Closed") p.ReopenReason = null;
    }

    protected override IQueryable<Problem> WithDetails(IQueryable<Problem> q) =>
        q.Include(x => x.Analyses).Include(x => x.Actions).ThenInclude(a => a.Raci);

    // The register shows the number of actions, not their content, and how many are overdue (F15,
    // finding 19): open and due before today, like reporting (M6).
    protected override async Task<IEnumerable<object>> ListItems(IQueryable<Problem> q)
    {
        var today = Clock.Today;
        return await q.Select(p => new
        {
            p.Id, p.Reference, p.Title, p.Status, p.Priority, p.Category, p.PerimeterId,
            p.AffectedService, p.OwnerId, p.OwnerDisplayName, p.CreatedByDisplayName, p.CreatedAt,
            ActionsCount = p.Actions.Count,
            OverdueActionsCount = p.Actions.Count(a => a.Status != "Done" && a.Status != "Cancelled"
                                                       && a.DueDate != null && a.DueDate < today)
        }).ToListAsync();
    }
}
