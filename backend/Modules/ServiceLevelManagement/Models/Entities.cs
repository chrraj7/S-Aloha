using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ServiceLevelManagement;

/// <summary>Service of the catalogue (ITIL, service level management). The title carries the name of the service.</summary>
public class ItService : Record
{
    public static readonly string[] Statuses = ["In design", "In service", "Retired"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["In design"] = ["In service"],
        ["In service"] = ["Retired"],
        ["Retired"] = [],
    };
    public static readonly string[] Criticalities = ["Low", "Medium", "High"];

    [MaxLength(10)] public string Criticality { get; set; } = "Medium";
    [MaxLength(150)] public string ServiceHours { get; set; } = "";    // e.g. Mon–Fri 8am–6pm (label)
    // SLM-14: structured service hours (ServiceCalendar); all empty: 24 hours a day, 7 days a week.
    [MaxLength(20)] public string WorkingDays { get; set; } = "";      // "1,2,3,4,5" (1 = Monday)
    [MaxLength(5)] public string? OpeningTime { get; set; }           // « 08:00 »
    [MaxLength(5)] public string? ClosingTime { get; set; }           // « 18:00 »
    [MaxLength(2000)] public string Holidays { get; set; } = "";      // « 2026-12-25 2027-01-01 »
    [MaxLength(64)] public string? TimeZone { get; set; }             // IANA; empty: the organisation's time zone (ORG-15)
    /// <summary>CAR-04: target RTO and RPO of the service, in hours.</summary>
    public int? RtoHours { get; set; }
    public int? RpoHours { get; set; }

    /// <summary>SLM-14: service hours; a service without a time zone follows the organisation's (ORG-15).</summary>
    public SAloha.Api.Core.Itil.ServiceCalendar Calendar(TimeZoneInfo organisationZone) =>
        SAloha.Api.Core.Itil.ServiceCalendar.Parse(WorkingDays, OpeningTime, ClosingTime, Holidays, TimeZone, organisationZone).Calendar
        ?? SAloha.Api.Core.Itil.ServiceCalendar.AlwaysOpen;
    public List<ServiceLevelAgreement> Agreements { get; set; } = new();
}

/// <summary>
/// Service level agreement: targets agreed with a customer for a service
/// (availability, incident resolution times per priority).
/// </summary>
public class ServiceLevelAgreement : Record
{
    public static readonly string[] Statuses = ["Draft", "Active", "Expired"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Draft"] = ["Active"],
        ["Active"] = ["Expired", "Draft"],
        ["Expired"] = [],   // a new agreement is created
    };

    public int ServiceId { get; set; }
    public ItService? Service { get; set; }
    [MaxLength(200)] public string Customer { get; set; } = "";
    public decimal? AvailabilityTarget { get; set; }                  // en %, ex. 99.5
    /// <summary>SLM-20, SLM-23: target share of incidents resolved on time, in %; without a target, no alert.</summary>
    public decimal? ComplianceTarget { get; set; }
    public int? ResolutionHoursP1 { get; set; }
    public int? ResolutionHoursP2 { get; set; }
    public int? ResolutionHoursP3 { get; set; }
    public int? ResolutionHoursP4 { get; set; }
    /// <summary>SLM-13: response times per priority (hours), measured on FirstResponseAt.</summary>
    public int? ResponseHoursP1 { get; set; }
    public int? ResponseHoursP2 { get; set; }
    public int? ResponseHoursP3 { get; set; }
    public int? ResponseHoursP4 { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public DateTime? ReviewDate { get; set; }
    public List<AgreementReview> Reviews { get; set; } = new();
}

/// <summary>SLM-22: review of an SLA — findings and decisions; postpones the next review.</summary>
public class AgreementReview
{
    public int Id { get; set; }
    public int AgreementId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public ServiceLevelAgreement? Agreement { get; set; }
    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(200)] public string ReviewedBy { get; set; } = "";
    [MaxLength(4000)] public string Findings { get; set; } = "";
    [MaxLength(4000)] public string Decisions { get; set; } = "";
    public DateTime? NextReviewDate { get; set; }
}

public record ItServiceDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? Criticality, string? ServiceHours, int? PerimeterId = null,
    string? WorkingDays = null, string? OpeningTime = null, string? ClosingTime = null, string? Holidays = null, string? TimeZone = null,
    int? RtoHours = null, int? RpoHours = null) : IRecordDto;

public record ServiceLevelAgreementDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    int ServiceId, string? Customer, decimal? AvailabilityTarget,
    int? ResolutionHoursP1, int? ResolutionHoursP2, int? ResolutionHoursP3, int? ResolutionHoursP4,
    DateTime? ValidFrom, DateTime? ValidTo, DateTime? ReviewDate, int? PerimeterId = null,
    int? ResponseHoursP1 = null, int? ResponseHoursP2 = null, int? ResponseHoursP3 = null, int? ResponseHoursP4 = null,
    decimal? ComplianceTarget = null) : IRecordDto;

public record AgreementReviewDto(string? Findings, string? Decisions, DateTime? NextReviewDate);
