using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ProjectManagement;

/// <summary>
/// Projects (docs/reference/practices/project-management.md). Any role proposes a project
/// and becomes its project manager if they do not name another one (PRJ-01); only the
/// project manager and the managers change it (PRJ-04).
/// </summary>
[Route("api/projects")]
public class ProjectsController(AppDbContext db) : RecordController<Project, ProjectDto, ProjectView>(db)
{
    protected override ProjectView View(Project e) => ProjectView.From(e);
    protected override string Code => "PRJ";
    protected override string LinkType => "project";
    protected override string[] Statuses => Project.Statuses;

    // Saved status, kept by CanEdit (called before RequiresManager): the validation is
    // judged on the move Scoping → In progress, not on the target status alone.
    private string? _savedStatus;

    protected override bool CanEdit(Project e)
    {
        _savedStatus = e.Status;
        // PRJ-04: project manager, or manager of the project's perimeter (PER-06).
        return IsManager || ProjectRights.IsOwner(e, User);
    }

    // PRJ-08: the project manager proposes, a manager validates the scoping (403 for the
    // project manager, even on their own project). Resuming a suspended project does not
    // require a new validation.
    protected override bool RequiresManager(string status) => status == "In progress" && _savedStatus == "Scoping";

    // PRJ-05: life cycle of the project.
    protected override IReadOnlyDictionary<string, string[]>? Transitions => new Dictionary<string, string[]>
    {
        ["Scoping"] = ["In progress", "Abandoned"],
        ["In progress"] = ["Suspended", "Closed", "Abandoned"],
        ["Suspended"] = ["In progress", "Abandoned"],
        // Closed and Abandoned are final: a relaunched project is a new project.
        ["Closed"] = [],
        ["Abandoned"] = [],
    };

    protected override string? Apply(Project e, ProjectDto dto, bool creating)
    {
        var error = Allowed.Check("Method", dto.Method, Methods.All);
        if (error is not null) return error;
        var unknown = (dto.Components ?? []).Except(Methods.Components).ToList();
        if (unknown.Count > 0) return $"Unknown component: {string.Join(", ", unknown)}.";
        if (dto.ToleranceCostPercent is < 0 || dto.ToleranceDays is < 0) return "A tolerance cannot be negative.";
        if (dto.Budget is < 0 || dto.ActualCost is < 0) return "An amount cannot be negative.";

        e.Method = dto.Method!;
        // PRJ-03: the method sets the components; the hybrid chooses them, at least one
        // (a project without a component would only have its information).
        var components = e.Method == Methods.Hybrid
            ? (dto.Components is { Length: > 0 } chosen ? chosen : Methods.DefaultComponents(Methods.Hybrid))
            : Methods.DefaultComponents(e.Method);
        e.Components = string.Join(",", Methods.Components.Where(components.Contains));
        e.StartDate = Dates.Utc(dto.StartDate);
        e.TargetEndDate = Dates.Utc(dto.TargetEndDate);
        if (e.StartDate is not null && e.TargetEndDate is not null && e.TargetEndDate < e.StartDate)
            return "The target end date comes before the start date.";
        e.Budget = dto.Budget; e.ActualCost = dto.ActualCost;
        e.Justification = dto.Justification; e.ExpectedBenefits = dto.ExpectedBenefits;
        e.ExpectedCosts = dto.ExpectedCosts; e.MajorRisks = dto.MajorRisks;
        e.ToleranceDays = dto.ToleranceDays; e.ToleranceCostPercent = dto.ToleranceCostPercent;
        e.ToleranceScope = dto.ToleranceScope; e.ToleranceQuality = dto.ToleranceQuality;
        e.AbandonReason = string.IsNullOrWhiteSpace(dto.AbandonReason) ? null : dto.AbandonReason.Trim();
        // PRJ-01: without a named project manager, the one who creates the project is it.
        if (creating && string.IsNullOrWhiteSpace(e.OwnerId))
        {
            e.OwnerType = "User"; e.OwnerId = Me; e.OwnerDisplayName = MyDisplay;
        }
        return null;
    }

    protected override string? CheckStatus(Project e, string status)
    {
        if (status == "In progress")
        {
            // PRJ-08: a validated project has a project manager and a schedule;
            // PRJ-06: in PRINCE2, a justified business case.
            if (string.IsNullOrWhiteSpace(e.OwnerId)) return "Appoint a project manager before starting the project.";
            if (e.StartDate is null || e.TargetEndDate is null) return "Fill in the start and target end dates before starting the project.";
            if (e.Has(Methods.BusinessCase) && string.IsNullOrWhiteSpace(e.Justification))
                return "The business case must be justified before starting the project.";
        }
        // PRJ-09: abandoning needs a reason.
        if (status == "Abandoned" && string.IsNullOrWhiteSpace(e.AbandonReason))
            return "Give the reason for abandoning it.";
        return null;
    }

    protected override void OnStatusChanged(Project e, string from)
    {
        e.ClosedAt = Project.Done.Contains(e.Status) ? DateTime.UtcNow : null;
        if (from == "Scoping" && e.Status == "In progress") { e.ValidatedAt = DateTime.UtcNow; e.ValidatedBy = MyDisplay; }
    }

    /// <summary>PRJ-10, PRJ-20: V-model phases or PRINCE2 stages proposed at creation, editable afterwards.</summary>
    protected override async Task OnCreatedAsync(Project p)
    {
        var (kind, names) = p.Has(Methods.Stages) ? ("Step", Methods.Prince2Stages)
            : p.Method == Methods.VModel ? ("Phase", Methods.VPhases) : ("", Array.Empty<string>());
        for (var i = 0; i < names.Length; i++)
            Db.ProjectPhases.Add(new ProjectPhase { ProjectId = p.Id, Kind = kind, Name = names[i], Order = i + 1, CreatedBy = Me });
        if (names.Length > 0) await Db.SaveChangesAsync();
    }

    /// <summary>
    /// Summary (PRJ-22, PRJ-30 to PRJ-33): progress per component, tolerances and forecast
    /// (schedule, cost) — "To watch" beyond the target, "Out of tolerance" beyond the
    /// tolerance.
    /// </summary>
    [HttpGet("{id:int}/summary")]
    public async Task<IActionResult> Summary(int id)
    {
        var p = await Db.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p is null || !await VisibleAsync(p)) return NotFound();
        var items = await Db.WorkItems.AsNoTracking().Where(w => w.ProjectId == id).ToListAsync();
        var phases = await Db.ProjectPhases.AsNoTracking().Where(x => x.ProjectId == id).ToListAsync();
        var deliverables = await Db.Deliverables.AsNoTracking().Where(x => x.ProjectId == id).ToListAsync();
        var milestones = await Db.Milestones.AsNoTracking().Where(x => x.ProjectId == id).ToListAsync();
        var risks = await Db.ProjectRisks.AsNoTracking().Where(x => x.ProjectId == id && x.Status == "Open").ToListAsync();
        var issues = await Db.ProjectIssues.AsNoTracking().CountAsync(x => x.ProjectId == id && x.Status != "Closed");
        var today = Clock.Today;
        var sprints = await Db.Sprints.AsNoTracking().Where(x => x.ProjectId == id).ToListAsync();

        return Ok(new
        {
            Components = p.Components.Split(',', StringSplitOptions.RemoveEmptyEntries),
            Tolerances = new { Time = ProjectHealth.TimeTolerance(p, today), Cost = ProjectHealth.CostTolerance(p) },
            // PRJ-22: forecast end date, and its position against the schedule tolerance.
            Forecast = ProjectHealth.ForecastEnd(p, items, sprints, phases, today),
            WorkItems = new
            {
                Total = items.Count, Done = items.Count(w => w.Status == "Done"),
                Points = items.Sum(w => w.Points ?? 0), PointsDone = items.Where(w => w.Status == "Done").Sum(w => w.Points ?? 0)
            },
            Phases = new
            {
                Total = phases.Count, Done = phases.Count(x => x.Status == "Done"),
                Current = phases.OrderBy(x => x.Order).FirstOrDefault(x => x.Status == "In progress")?.Name
            },
            Deliverables = new { Total = deliverables.Count, Validated = deliverables.Count(x => x.Status == "Validated") },
            Milestones = new
            {
                Total = milestones.Count, Achieved = milestones.Count(x => x.AchievedAt != null),
                Late = milestones.Count(x => x.AchievedAt == null && x.DueDate != null && x.DueDate.Value.Date < today)
            },
            Risks = new { Open = risks.Count, Critical = risks.Count(r => r.Score >= 15) },
            OpenIssues = issues
        });
    }
}

/// <summary>Rights common to the project and its elements.</summary>
public static class ProjectRights
{
    /// <summary>PRJ-04: project manager (owner of the project) or manager of its perimeter (PER-06).</summary>
    public static bool IsLead(Project p, System.Security.Claims.ClaimsPrincipal user, Core.Perimeters.PerimeterScope scope) =>
        scope.ManagerOn(p.PerimeterId) || IsOwner(p, user);

    /// <summary>The project manager is a person (not a group).</summary>
    public static bool IsOwner(Project p, System.Security.Claims.ClaimsPrincipal user) =>
        p.OwnerType != "Group" && p.OwnerId is not null
        && string.Equals(p.OwnerId, user.Identity?.Name, StringComparison.OrdinalIgnoreCase);
}
