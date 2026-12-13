using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ProjectManagement;

/// <summary>
/// Project management methods and the components they enable (PRJ-02, ADR-0015).
/// The component, not the method, decides on a tab and its rules: a hybrid project
/// combines the components freely.
/// </summary>
public static class Methods
{
    public const string Scrum = "Scrum", Kanban = "Kanban", VModel = "V-model", Prince2 = "PRINCE2", Hybrid = "Hybrid";
    public static readonly string[] All = [Scrum, Kanban, VModel, Prince2, Hybrid];

    // Components
    public const string Backlog = "backlog", Sprints = "sprints", Board = "board", Burndown = "burndown",
        Phases = "phases", Milestones = "milestones", Deliverables = "deliverables",
        Stages = "stages", BusinessCase = "business-case", Risks = "risks", Issues = "issues", Tolerances = "tolerances";
    public static readonly string[] Components =
        [Backlog, Sprints, Board, Burndown, Phases, Milestones, Deliverables, Stages, BusinessCase, Risks, Issues, Tolerances];

    /// <summary>Components of a method (PRJ-03); for the hybrid, the default proposal.</summary>
    public static string[] DefaultComponents(string method) => method switch
    {
        Scrum => [Backlog, Sprints, Board, Burndown],
        Kanban => [Backlog, Board],
        VModel => [Phases, Milestones, Deliverables],
        Prince2 => [Stages, BusinessCase, Risks, Issues, Tolerances],
        _ => [Phases, Milestones, Deliverables, Backlog, Sprints, Board, Burndown, Risks]
    };

    /// <summary>Phases proposed when a V-model project is created (PRJ-10), editable afterwards.</summary>
    public static readonly string[] VPhases =
    [
        "Specifications", "High-level design", "Detailed design", "Development",
        "Unit testing", "Integration testing", "Acceptance", "Go-live"
    ];

    /// <summary>PRINCE2 management stages proposed (PRJ-20).</summary>
    public static readonly string[] Prince2Stages = ["Starting up", "Initiation", "Delivery 1", "Closing"];
}

/// <summary>
/// Project (PRJ-YYYY-NNNN): the owner is the project manager.
/// Business case and tolerances: PRINCE2, or hybrid if enabled.
/// </summary>
public class Project : Record
{
    public static readonly string[] Statuses = ["Scoping", "In progress", "Suspended", "Closed", "Abandoned"];
    public static readonly string[] Done = ["Closed", "Abandoned"];

    [MaxLength(20)] public string Method { get; set; } = Methods.Scrum;
    /// <summary>Enabled components, separated by commas (see <see cref="Methods.Components"/>).</summary>
    [MaxLength(200)] public string Components { get; set; } = "";
    public DateTime? StartDate { get; set; }
    public DateTime? TargetEndDate { get; set; }
    public decimal? Budget { get; set; }
    public decimal? ActualCost { get; set; }
    // Business case (PRINCE2)
    public string? Justification { get; set; }
    public string? ExpectedBenefits { get; set; }
    public string? ExpectedCosts { get; set; }
    public string? MajorRisks { get; set; }
    // Tolerances (PRINCE2): beyond them, the project manager raises an exception.
    public int? ToleranceDays { get; set; }
    public decimal? ToleranceCostPercent { get; set; }
    [MaxLength(500)] public string? ToleranceScope { get; set; }
    [MaxLength(500)] public string? ToleranceQuality { get; set; }
    public DateTime? ClosedAt { get; set; }
    /// <summary>Validation of the scoping by a manager (PRJ-08).</summary>
    [MaxLength(200)] public string? ValidatedBy { get; set; }
    public DateTime? ValidatedAt { get; set; }
    /// <summary>Abandonment reason, required to abandon (PRJ-09).</summary>
    public string? AbandonReason { get; set; }

    public bool Has(string component) => Components.Split(',').Contains(component);
}

public record ProjectDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? Method, string[]? Components, DateTime? StartDate, DateTime? TargetEndDate,
    decimal? Budget, decimal? ActualCost,
    string? Justification, string? ExpectedBenefits, string? ExpectedCosts, string? MajorRisks,
    int? ToleranceDays, decimal? ToleranceCostPercent, string? ToleranceScope, string? ToleranceQuality,
    string? AbandonReason = null, int? PerimeterId = null) : IRecordDto;

/// <summary>Element attached to a project (phase, sprint, work item…).</summary>
public abstract class ProjectPart
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    [JsonIgnore] public Project? Project { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(200)] public string CreatedBy { get; set; } = "";
}

/// <summary>Phase (V-model) or management stage (PRINCE2), sequential.</summary>
public class ProjectPhase : ProjectPart
{
    public static readonly string[] Kinds = ["Phase", "Step"];
    public static readonly string[] Statuses = ["Upcoming", "In progress", "Done"];
    [MaxLength(10)] public string Kind { get; set; } = "Phase";
    [MaxLength(150)] public string Name { get; set; } = "";
    public int Order { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Upcoming";
    /// <summary>End-of-stage validation (PRINCE2, PRJ-21).</summary>
    [MaxLength(200)] public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

public class Milestone : ProjectPart
{
    [MaxLength(150)] public string Name { get; set; } = "";
    public int? PhaseId { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? AchievedAt { get; set; }
}

public class Deliverable : ProjectPart
{
    public static readonly string[] Statuses = ["To produce", "In progress", "Delivered", "Validated"];
    [MaxLength(150)] public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int? PhaseId { get; set; }
    public DateTime? DueDate { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "To produce";
    [MaxLength(200)] public string? ValidatedBy { get; set; }
    public DateTime? ValidatedAt { get; set; }
}

public class Sprint : ProjectPart
{
    public static readonly string[] Statuses = ["Scheduled", "Active", "Closed"];
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(500)] public string Goal { get; set; } = "";
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Scheduled";
}

/// <summary>User story, task or bug: backlog, sprint, board.</summary>
public class WorkItem : ProjectPart
{
    public static readonly string[] Types = ["User story", "Task", "Bug"];
    public static readonly string[] Statuses = ["To do", "In progress", "In review", "Done"];
    [MaxLength(20)] public string Type { get; set; } = "User story";
    [MaxLength(200)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string AcceptanceCriteria { get; set; } = "";
    public int? Points { get; set; }
    /// <summary>Priority order in the backlog: the smallest first.</summary>
    public int Rank { get; set; }
    public int? SprintId { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "To do";
    [MaxLength(200)] public string? AssigneeId { get; set; }
    [MaxLength(250)] public string? AssigneeDisplayName { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class ProjectRisk : ProjectPart
{
    public static readonly string[] Responses = ["Avoid", "Reduce", "Transfer", "Share", "Accept"];
    public static readonly string[] Statuses = ["Open", "Closed"];
    [MaxLength(200)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int Probability { get; set; } = 3;   // 1 to 5
    public int Impact { get; set; } = 3;        // 1 to 5
    public int Score => Probability * Impact;
    [MaxLength(20)] public string Response { get; set; } = "Reduce";
    [MaxLength(250)] public string? OwnerDisplayName { get; set; }
    [MaxLength(20)] public string Status { get; set; } = "Open";
}

/// <summary>Project issue (PRINCE2 "issue"): distinct from an ITIL incident.</summary>
public class ProjectIssue : ProjectPart
{
    public static readonly string[] Types = ["Request for change", "Off-specification", "Problem or concern"];
    public static readonly string[] Severities = ["Low", "Medium", "High"];
    public static readonly string[] Statuses = ["Open", "In progress", "Closed"];
    [MaxLength(30)] public string Type { get; set; } = "Problem or concern";
    [MaxLength(200)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    [MaxLength(10)] public string Severity { get; set; } = "Medium";
    [MaxLength(20)] public string Status { get; set; } = "Open";
    public string? Resolution { get; set; }
    public DateTime? ClosedAt { get; set; }
}

public record PhaseDto(string? Kind, string Name, int? Order, DateTime? PlannedStart, DateTime? PlannedEnd, string? Status);
public record MilestoneDto(string Name, int? PhaseId, DateTime? DueDate, bool Achieved);
public record DeliverableDto(string Name, string? Description, int? PhaseId, DateTime? DueDate, string? Status);
public record SprintDto(string Name, string? Goal, DateTime? StartDate, DateTime? EndDate, string? Status);
public record WorkItemDto(string? Type, string Title, string? Description, string? AcceptanceCriteria, int? Points,
    int? Rank, int? SprintId, string? Status, string? AssigneeId, string? AssigneeDisplayName);
public record RiskDto(string Title, string? Description, int Probability, int Impact, string? Response, string? OwnerDisplayName, string? Status);
public record IssueDto(string? Type, string Title, string? Description, string? Severity, string? Status, string? Resolution);
