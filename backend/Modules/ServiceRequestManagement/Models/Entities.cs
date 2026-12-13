using SAloha.Api.Core.Itil;
using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ServiceRequestManagement;

/// <summary>
/// Service request (ITIL, service request management): predefined request
/// initiated by a user (access, hardware, information…).
/// </summary>
public class ServiceRequest : Record, IServiceBound
{
    public static readonly string[] Statuses = ["Submitted", "Approved", "Rejected", "Cancelled", "In progress", "Fulfilled", "Closed"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Submitted"] = ["Approved", "Rejected", "Cancelled"],
        ["Approved"] = ["In progress", "Cancelled"],
        ["In progress"] = ["Fulfilled"],
        ["Fulfilled"] = ["In progress", "Closed"],
        ["Rejected"] = [],
        ["Cancelled"] = [],
        ["Closed"] = [],
    };
    public static readonly string[] Done = ["Rejected", "Cancelled", "Fulfilled", "Closed"];

    [MaxLength(200)] public string RequestedItem { get; set; } = "";          // requested item
    [MaxLength(150)] public string AffectedService { get; set; } = "";        // SLM-10: name of the service, copied from the catalogue
    public int? ServiceId { get; set; }                                       // SLM-10: service of the catalogue
    [MaxLength(200)] public string? RequestedFor { get; set; }                // beneficiary (sAMAccountName)
    [MaxLength(250)] public string? RequestedForDisplayName { get; set; }
    public DateTime? DueDate { get; set; }
    public string? RejectionReason { get; set; }                          // reason passed on to the requester (REQ-06)
    [MaxLength(200)] public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? FulfilledAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime? CancelledAt { get; set; }                            // REQ-09: cancellation by the requester
    public int? CatalogItemId { get; set; }                               // REQ-20: model of the request catalogue
    /// <summary>REQ-10: reason for the dispute of a fulfilled request.</summary>
    public string? ContestReason { get; set; }
    /// <summary>REQ-12: cancellation reason (requalification into a change or an incident).</summary>
    public string? CancelReason { get; set; }

    /// <summary>REQ-10: time allowed to dispute a fulfilled request, in working days.</summary>
    public const int ContestBusinessDays = 5;
    /// <summary>REQ-32: satisfaction survey (score 1 to 5, comment), optional, at closure.</summary>
    public int? SatisfactionScore { get; set; }
    public string? SatisfactionComment { get; set; }
    public DateTime? SatisfactionAt { get; set; }
    /// <summary>REQ-11: automatic closure, 5 working days after fulfilment without a dispute.</summary>
    public bool AutoClosed { get; set; }

    /// <summary>
    /// REQ-30: overdue the day after the due date, as long as it is neither fulfilled, nor closed, nor rejected, nor cancelled.
    /// The due date computed from the model's time is an instant, compared with <paramref name="startOfToday"/> (midnight of
    /// the day, organisation time, in UTC); a day entered in the form is stored at midnight UTC like any calendar date and is
    /// compared with <paramref name="today"/>, the organisation's date of the day (ORG-11, ORG-12).
    /// </summary>
    public bool IsOverdue(DateTime today, DateTime startOfToday) =>
        DueDate is { } due && !Done.Contains(Status) && (IsDay(due) ? due < today : due < startOfToday);

    /// <summary>A due date entered as a day (midnight UTC), not computed.</summary>
    public static bool IsDay(DateTime due) => due.TimeOfDay == TimeSpan.Zero;
}

public record ServiceRequestDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? RequestedItem, string? RequestedFor, string? RequestedForDisplayName,
    DateTime? DueDate, string? RejectionReason = null, int? PerimeterId = null,
    int? ServiceId = null, string? AffectedService = null, int? CatalogItemId = null, string? ContestReason = null) : IRecordDto;

/// <summary>REQ-12: requalification of a request into a change ("change") or an incident ("incident").</summary>
public record RequalifyDto(string Target, string? Reason);

/// <summary>
/// REQ-20: model of the request catalogue, kept by the managers — requested item, service of
/// the catalogue, approval required (REQ-21), target time in service hours (REQ-22), AD
/// fulfilment group (REQ-23), active or not.
/// </summary>
public class RequestCatalogItem
{
    public int Id { get; set; }
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(2000)] public string Description { get; set; } = "";
    public int? ServiceId { get; set; }
    public bool RequiresApproval { get; set; } = true;
    public int? TargetHours { get; set; }
    [MaxLength(200)] public string? FulfillmentGroup { get; set; }
    public bool Active { get; set; } = true;
    [MaxLength(200)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    /// <summary>REQ-24: predefined tasks, in order.</summary>
    public List<RequestCatalogTask> Tasks { get; set; } = [];
}

public record RequestCatalogItemDto(string Name, string? Description, int? ServiceId, bool RequiresApproval,
    int? TargetHours, string? FulfillmentGroup, bool Active = true, List<RequestCatalogTaskDto>? Tasks = null);
