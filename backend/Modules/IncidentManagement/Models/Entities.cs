using SAloha.Api.Core.Itil;
using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.IncidentManagement;

/// <summary>
/// Incident (ITIL, incident management): interruption or degradation of a
/// service, to be restored as soon as possible.
/// </summary>
public class Incident : Record, IServiceBound
{
    /// <summary>INC-11: reopening window; INC-10: automatic closure at its end (#335).</summary>
    public const int ReopenBusinessDays = 10;

    public static readonly string[] Statuses = ["New", "In progress", "On hold", "Resolved", "Closed"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["New"] = ["In progress", "Resolved"],
        ["In progress"] = ["On hold", "Resolved"],
        ["On hold"] = ["In progress"],
        ["Resolved"] = ["In progress", "Closed"],
        ["Closed"] = [],   // a closed incident is not reopened: a new one is created, linked
    };
    public static readonly string[] Done = ["Resolved", "Closed"];
    /// <summary>Resolution codes (INC-08).</summary>
    public static readonly string[] ResolutionCodes =
        ["Fix applied", "Workaround", "Resolved without action", "Not reproducible", "Duplicate"];

    [MaxLength(10)] public string Impact { get; set; } = "Medium";    // Low, Medium, High
    [MaxLength(10)] public string Urgency { get; set; } = "Medium"; // Low, Medium, High
    [MaxLength(10)] public string Priority { get; set; } = "P3";     // P1..P4 (derived from impact x urgency)
    [MaxLength(100)] public string Category { get; set; } = "";
    [MaxLength(150)] public string AffectedService { get; set; } = "";
    public int? ServiceId { get; set; }                                  // SLM-10, INC-20: service of the catalogue
    public bool IsMajor { get; set; }                                // major incident
    /// <summary>INC-04: reporting channel.</summary>
    public static readonly string[] Channels = ["Portal", "Phone", "Email", "Monitoring", "On site"];
    [MaxLength(20)] public string? Channel { get; set; }
    /// <summary>INC-05: affected user (business reporter), distinct from the agent who records it.</summary>
    [MaxLength(200)] public string? CallerId { get; set; }
    [MaxLength(250)] public string? CallerDisplayName { get; set; }
    /// <summary>INC-17: reason for the last functional escalation to another group.</summary>
    public string? EscalationReason { get; set; }
    /// <summary>INC-40: security (cyber) incident, marked by any role.</summary>
    public bool IsSecurity { get; set; }
    /// <summary>INC-41: regulatory qualification by a manager; null until it is done.</summary>
    public DateTime? QualifiedAt { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(200)] public string? QualifiedBy { get; set; }
    /// <summary>INC-41: significant incident under NIS 2, and its reason.</summary>
    public bool? Nis2Important { get; set; }
    public string? Nis2Reason { get; set; }
    /// <summary>INC-41: personal data breach (GDPR), and its reason.</summary>
    public bool? PersonalDataBreach { get; set; }
    public string? PersonalDataBreachReason { get; set; }
    public string? Resolution { get; set; }
    [MaxLength(30)] public string? ResolutionCode { get; set; }         // INC-08
    public DateTime? FirstResponseAt { get; set; }                       // first response (INC-06)
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int ReopenCount { get; set; }                                 // INC-11: number of reopenings
    /// <summary>INC-27: observed start of the interruption, optional (MTTD = creation − start).</summary>
    public DateTime? OccurredAt { get; set; }
    /// <summary>INC-21: resolution due date taken from the service's Active SLA; null without an SLA.</summary>
    public DateTime? ResolutionDueAt { get; set; }
    public DateTime? ResponseDueAt { get; set; }                         // SLM-13: response due date
    /// <summary>The owner has changed since creation (INC-23).</summary>
    public bool OwnerChanged { get; set; }
    /// <summary>INC-23: resolved without going through In progress or changing owner; null until resolved.</summary>
    public bool? FirstContactResolution { get; set; }
    public string? ReopenReason { get; set; }                            // INC-11: reopening reason
    /// <summary>INC-07: reasons for putting on hold (closed values).</summary>
    public static readonly string[] OnHoldReasons = ["Awaiting user", "Awaiting supplier", "Awaiting change"];
    [MaxLength(30)] public string? OnHoldReason { get; set; }            // INC-07
    public DateTime? OnHoldSince { get; set; }                           // INC-22: start of the current hold
    public int HeldMinutes { get; set; }                                 // INC-22: cumulated hold, in service minutes
    /// <summary>INC-16: parent incident (same outage); one level only: a parent has no parent itself.</summary>
    public int? ParentId { get; set; }
    /// <summary>
    /// INC-16, SOC-20: field of the audit log that traces, on the child, its attachment and detachment (references of
    /// the old and the new parent); assisted drafting reads the date of the attachment there (RED-05).
    /// </summary>
    public const string ParentField = "parent incident";

    /// <summary>INC-26: time, in working days, after which an On hold incident comes up to its owner.</summary>
    public const int HoldFollowUpBusinessDays = 5;

    /// <summary>INC-26: follow-up reason of an incident On hold for more than 5 working days, otherwise null.</summary>
    public string? HoldFollowUp(DateTime now) =>
        Status == "On hold" && OnHoldSince is { } since && now > Dates.AddBusinessDays(since, HoldFollowUpBusinessDays)
            ? $"On hold since {since:dd/MM/yyyy} ({OnHoldReason ?? "sans motif"})" : null;

    /// <summary>INC-24: SLA state computed when read (record, register, console, reporting).</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string SlaState => IncidentSla.State(this, DateTime.UtcNow);
}

public record IncidentDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? Impact, string? Urgency, string? Category, string? AffectedService,
    bool IsMajor, string? Resolution, string? ResolutionCode = null,
    string? ReopenReason = null, DateTime? OccurredAt = null, int? PerimeterId = null, int? ServiceId = null,
    string? OnHoldReason = null, bool? IsSecurity = null, string? Channel = null, string? CallerId = null,
    string? CallerDisplayName = null, string? EscalationReason = null) : IRecordDto;

/// <summary>INC-16: attachment to a parent incident, named by its reference; empty: detached.</summary>
public record IncidentParentDto(string? ParentReference);

/// <summary>INC-16: an incident of the family (parent or child).</summary>
public record IncidentRelative(int Id, string Reference, string Title, string Status, string Priority);

/// <summary>INC-41: regulatory qualification of a cyber incident; <c>AwareAt</c>: awareness, if other than the creation.</summary>
public record IncidentQualificationDto(bool Nis2Important, string? Nis2Reason, bool PersonalDataBreach, string? PersonalDataBreachReason,
    DateTime? AwareAt = null);
