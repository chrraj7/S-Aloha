using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ChangeEnablement;

/// <summary>
/// Change (ITIL, change enablement): assessed, authorised, then scheduled
/// on the change calendar.
/// </summary>
public class Change : Record
{
    public static readonly string[] Statuses = ["Requested", "Assessed", "Authorised", "Rejected", "Scheduled", "Implemented", "Closed"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Requested"] = ["Assessed"],
        ["Assessed"] = ["Authorised", "Rejected"],
        ["Authorised"] = ["Scheduled"],
        ["Scheduled"] = ["Implemented"],
        ["Implemented"] = ["Closed"],
        ["Rejected"] = [],
        ["Closed"] = [],
    };
    public static readonly string[] Done = ["Rejected", "Closed"];
    public static readonly string[] Types = ["Standard", "Normal", "Emergency"];
    public static readonly string[] Risks = ["Low", "Medium", "High"];
    public static readonly string[] Outcomes = ["Successful", "Failed"];

    [MaxLength(10)] public string ChangeType { get; set; } = "Normal"; // Standard (pre-authorised), Normal, Emergency
    [MaxLength(10)] public string Risk { get; set; } = "Medium";
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
    public string ImplementationPlan { get; set; } = "";
    public string BackoutPlan { get; set; } = "";                     // rollback
    [MaxLength(10)] public string? Outcome { get; set; }              // Successful, Failed
    public string? RejectionReason { get; set; }                      // reason passed on to the requester (CHG-17)
    [MaxLength(200)] public string? AuthorizedBy { get; set; }
    public DateTime? AuthorizedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    /// <summary>CHG-14: actual implementation dates.</summary>
    public DateTime? ActualStart { get; set; }
    public DateTime? ActualEnd { get; set; }
    /// <summary>CHG-15: post-implementation review (what happened, causes, lessons).</summary>
    public string? PirNotes { get; set; }
    /// <summary>CHG-22: comment of the authority that authorises a change in calendar conflict.</summary>
    public string? ConflictComment { get; set; }
    /// <summary>CHG-31: entry into Implemented (follow-up after 2 working days without closure).</summary>
    public DateTime? ImplementedAt { get; set; }
    /// <summary>CHG-26: standard model whose plans a Standard change takes over.</summary>
    public int? StandardModelId { get; set; }

    /// <summary>CHG-20: a Normal change with High risk is authorised by the CAB (two managers).</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool RequiresCab => ChangeType == "Normal" && Risk == "High";

    /// <summary>CHG-14: the implementation went past the planned end (finished after it, or still in progress after it).</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool Overrun => PlannedEnd is { } end
        && (ActualEnd is { } actual ? actual > end : Status == "Implemented" && DateTime.UtcNow > end);

    /// <summary>
    /// CHG-30, CHG-31: follow-up due — Scheduled whose planned end has passed without implementation;
    /// Implemented for more than 2 working days without being Closed. Null otherwise.
    /// </summary>
    public string? FollowUp(DateTime now) =>
        Status == "Scheduled" && PlannedEnd is { } end && end < now ? "Planned end passed without implementation"
        : Status == "Implemented" && (ImplementedAt ?? ActualStart ?? UpdatedAt) is var since
          && now > Core.Records.Dates.AddBusinessDays(since, 2) ? "Implemented for more than 2 working days, not closed"
        : null;
}

public record ChangeDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? ChangeType, string? Risk, DateTime? PlannedStart, DateTime? PlannedEnd,
    string? ImplementationPlan, string? BackoutPlan, string? Outcome, string? RejectionReason = null, int? PerimeterId = null,
    DateTime? ActualStart = null, DateTime? ActualEnd = null, string? PirNotes = null, int? StandardModelId = null,
    string? ConflictComment = null) : IRecordDto;

/// <summary>CHG-20: decision of a CAB member on a Normal change with High risk.</summary>
public class ChangeApproval
{
    public int Id { get; set; }
    public int ChangeId { get; set; }
    [MaxLength(200)] public string Approver { get; set; } = "";
    [MaxLength(250)] public string ApproverDisplayName { get; set; } = "";
    public bool Approved { get; set; }
    [MaxLength(2000)] public string Comment { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow;
}

/// <summary>CHG-25: freeze period — no change (except Emergency) is scheduled on it.</summary>
public class ChangeFreeze
{
    public int Id { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    [MaxLength(500)] public string Reason { get; set; } = "";
    [MaxLength(200)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>CHG-26: standard change model — template plans and risk, already assessed.</summary>
public class StandardChangeModel
{
    public int Id { get; set; }
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(2000)] public string Description { get; set; } = "";
    public string ImplementationPlan { get; set; } = "";
    public string BackoutPlan { get; set; } = "";
    [MaxLength(10)] public string Risk { get; set; } = "Low";
    public bool Active { get; set; } = true;
    [MaxLength(200)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    /// <summary>CHG-27: suspended on the failure of a change created from it, until a manager reviews it.</summary>
    public DateTime? SuspendedAt { get; set; }
    public int? SuspendedByChangeId { get; set; }
    [MaxLength(20)] public string? SuspendedByChange { get; set; }
    /// <summary>CHG-27: last review after suspension (manager, date, conclusion).</summary>
    public DateTime? ReviewedAt { get; set; }
    [MaxLength(200)] public string? ReviewedBy { get; set; }
    public string? ReviewNote { get; set; }
}

public record ApprovalDto(bool Approve, string? Comment);
public record FreezeDto(DateTime Start, DateTime End, string? Reason);
/// <summary>CHG-27: review of a suspended model; <c>Keep</c> false: the model is deactivated.</summary>
public record StandardModelReviewDto(string Note, bool Keep = true);

public record StandardChangeModelDto(string Name, string? Description, string? ImplementationPlan, string? BackoutPlan,
    string? Risk, bool Active = true);
