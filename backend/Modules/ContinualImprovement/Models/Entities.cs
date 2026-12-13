using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ContinualImprovement;

/// <summary>
/// Improvement initiative (ITIL, continual improvement), recorded in the continual
/// improvement register (CIR) and followed through the seven steps of the continual
/// improvement model. The description carries the opportunity.
/// </summary>
public class Improvement : Record
{
    public static readonly string[] Statuses = ["Proposed", "Validated", "In progress", "Completed", "Abandoned"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Proposed"] = ["Validated", "Abandoned"],
        ["Validated"] = ["In progress", "Abandoned"],
        ["In progress"] = ["Completed", "Abandoned"],
        ["Abandoned"] = ["Proposed"],
        ["Completed"] = [],
    };
    public static readonly string[] Done = ["Completed", "Abandoned"];
    public static readonly string[] Priorities = ["Low", "Medium", "High"];
    /// <summary>CSI-10: source of the improvement.</summary>
    public static readonly string[] Sources = ["Suggestion", "Incident", "Problem", "SLA", "Audit", "Customer feedback"];

    /// <summary>CSI-12: priority derived from value and effort (1 to 3).</summary>
    public static string PriorityOf(int value, int effort) =>
        value == 3 && effort <= 2 ? "High" : value == 1 && effort >= 2 ? "Low" : "Medium";
    /// <summary>ITIL continual improvement model, steps 1 to 7.</summary>
    public static readonly string[] Steps =
    [
        "What is the vision?", "Where are we now?", "Where do we want to be?",
        "How do we get there?", "Take action", "Did we get there?",
        "How do we keep the momentum going?"
    ];

    public int Step { get; set; } = 1;
    [MaxLength(10)] public string Priority { get; set; } = "Medium";
    public string Benefit { get; set; } = "";              // expected value
    [MaxLength(300)] public string Baseline { get; set; } = "";   // baseline measure
    [MaxLength(300)] public string Target { get; set; } = "";     // target measure
    public string? Outcome { get; set; }                   // result observed
    public string? AbandonReason { get; set; }             // motif d'abandon (CSI-13)
    [MaxLength(20)] public string Source { get; set; } = "Suggestion";   // CSI-10
    public int? Value { get; set; }                        // CSI-12: business value, 1 to 3
    public int? Effort { get; set; }                       // CSI-12: estimated effort, 1 to 3
    public DateTime? DueDate { get; set; }
    [MaxLength(200)] public string? ValidatedBy { get; set; }
    public DateTime? ValidatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    /// <summary>CSI-15: durability check (step 7) — date, then the owner's conclusion.</summary>
    public DateTime? FollowUpDate { get; set; }
    public DateTime? FollowUpDoneAt { get; set; }
    [MaxLength(200)] public string? FollowUpDoneBy { get; set; }
    public bool? FollowUpHolds { get; set; }
    public string? FollowUpNote { get; set; }
}

public record ImprovementDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    int Step, string? Priority, string? Benefit, string? Baseline, string? Target,
    string? Outcome, DateTime? DueDate, string? AbandonReason = null, int? PerimeterId = null,
    string? Source = null, int? Value = null, int? Effort = null, string? OriginReference = null,
    DateTime? FollowUpDate = null) : IRecordDto;

/// <summary>CSI-15: conclusion of the durability check; if the result does not hold, a new improvement is opened.</summary>
public record FollowUpDto(bool Holds, string? Note);
