using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// Configuration item (ITIL, service configuration management): component to manage in order to
/// deliver a service. The title carries the name of the CI.
/// </summary>
public class ConfigurationItem : Record
{
    public static readonly string[] Statuses = ["Scheduled", "In service", "Out of service", "Retired"];
    /// <summary>Allowed transitions (SOC-05, § 4 of the practice); empty list: final status.</summary>
    public static readonly Dictionary<string, string[]> Transitions = new()
    {
        ["Scheduled"] = ["In service", "Retired"],
        ["In service"] = ["Out of service", "Retired"],
        ["Out of service"] = ["In service", "Retired"],
        ["Retired"] = [],
    };
    public static readonly string[] Types =
        ["Application", "Server", "Database", "Network", "Storage", "Workstation", "Software", "Other", "Data"];
    /// <summary>CAR-02: types that carry an RTO, an RPO and the GDPR sensitivity (an application, a data set).</summary>
    public static readonly string[] ContinuityTypes = ["Application", "Data"];
    /// <summary>CAR-15: automation of the rebuild, confidence level of the record.</summary>
    public static readonly string[] Automations = ["None", "Partial", "Full"];
    public static readonly string[] Confidences = ["Low", "Medium", "High"];
    public static readonly string[] Environments = ["Production", "Acceptance", "Development", "Other"];
    /// <summary>Statuses where the "In service" fields of the portfolio and the hardware are required (CFG-43, CFG-44).</summary>
    public static readonly string[] InOperation = ["In service", "Out of service"];
    /// <summary>Types that carry a network and hardware identification (§ 3.2, § 3.4).</summary>
    public static readonly string[] HardwareTypes = ["Server", "Network", "Storage", "Workstation"];
    /// <summary>CFG-44: types whose manufacturer, serial number and location are required (a Server may be a VM).</summary>
    public static readonly string[] PhysicalTypes = ["Network", "Storage", "Workstation"];
    public static readonly string[] Criticalities = ["Vital", "Major", "Standard", "Minor"];
    public static readonly string[] AppLifecycles = ["Study", "Development", "Accreditation", "In production", "Deprecated", "Retired"];

    /// <summary>CFG-15: last attestation of the record by the owner or a manager.</summary>
    public DateTime? LastVerifiedAt { get; set; }
    [MaxLength(200)] public string? LastVerifiedBy { get; set; }
    [MaxLength(30)] public string CiType { get; set; } = "Other";
    [MaxLength(20)] public string Environment { get; set; } = "Production";
    [MaxLength(150)] public string Location { get; set; } = "";

    // Technical identification (§ 3.2): reconciliation criteria of discovery (CFG-41).
    [MaxLength(45)] public string? IpAddress { get; set; }
    [MaxLength(17)] public string? MacAddress { get; set; }
    [MaxLength(150)] public string? OperatingSystem { get; set; }

    // Application portfolio (§ 3.3, CFG-43, CFG-48).
    [MaxLength(20)] public string? AppCode { get; set; }
    [MaxLength(100)] public string? BusinessUnit { get; set; }
    [MaxLength(10)] public string? BusinessOwnerType { get; set; }
    [MaxLength(200)] public string? BusinessOwnerId { get; set; }
    [MaxLength(250)] public string? BusinessOwnerDisplayName { get; set; }
    [MaxLength(10)] public string? TechnicalOwnerType { get; set; }
    [MaxLength(200)] public string? TechnicalOwnerId { get; set; }
    [MaxLength(250)] public string? TechnicalOwnerDisplayName { get; set; }
    [MaxLength(10)] public string? Criticality { get; set; }
    public int? RtoHours { get; set; }
    public int? RpoHours { get; set; }
    public bool GdprSensitive { get; set; }
    public bool Nis2Scope { get; set; }
    [MaxLength(30)] public string? AppLifecycle { get; set; }

    // Hardware assets (§ 3.4, CFG-44, CFG-47).
    [MaxLength(100)] public string? Vendor { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(100)] public string? SerialNumber { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? WarrantyExpiry { get; set; }
    public DateTime? EndOfSupport { get; set; }

    // Rebuild record (CAR-15): kept through its own route, outside the entry of the CI.
    public decimal? RebuildHours { get; set; }
    [MaxLength(150)] public string? RecoverySite { get; set; }
    /// <summary>Rebuild procedure: a knowledge article.</summary>
    public int? ProcedureArticleId { get; set; }
    [MaxLength(10)] public string? RebuildAutomation { get; set; }
    [MaxLength(100)] public string? AutomationTool { get; set; }
    [MaxLength(10)] public string? RebuildConfidence { get; set; }

    /// <summary>CFG-16: attributes specific to the type (<see cref="CiAttributes"/>), as JSON.</summary>
    public Dictionary<string, string> Attributes { get; set; } = new();

    public List<CiRelationship> Outgoing { get; set; } = new();   // this CI → others
    public List<CiRelationship> Incoming { get; set; } = new();   // others → this CI
}

/// <summary>Directed relationship between two CIs: "source" depends on / hosts… "target".</summary>
public class CiRelationship
{
    public static readonly string[] Types = ["Depends on", "Hosts", "Part of", "Connects to", "Owns", "Reads", "Writes"];
    /// <summary>CAR-03: relationships from an application to data.</summary>
    public static readonly string[] DataTypes = ["Owns", "Reads", "Writes"];

    /// <summary>
    /// Direction in which an outage propagates (CFG-05, CAR-03). "Source depends on / connects to
    /// target" and "application owns / reads / writes data": the outage of the target affects the
    /// source. "Source hosts / is part of target": the outage of the source affects the target.
    /// </summary>
    public static bool FailureFlowsFromTarget(string type) => type is "Depends on" or "Connects to" or "Owns" or "Reads" or "Writes";

    /// <summary>
    /// CAR-03: a data relationship goes from an Application to Data (400); data have at most one
    /// owning application (409). HTTP code and message, or null.
    /// </summary>
    public static async Task<(int Status, string Message)?> DataRefusalAsync(SAloha.Api.Core.Data.AppDbContext db,
        ConfigurationItem source, ConfigurationItem target, string type)
    {
        if (!DataTypes.Contains(type)) return null;
        if (source.CiType != "Application" || target.CiType != "Data")
            return (400, $"“{type}” links an application to data: the source is of type Application, the target of type Data.");
        if (type == "Owns")
        {
            var owner = await db.CiRelationships.Where(r => r.TargetId == target.Id && r.Type == "Owns" && r.SourceId != source.Id)
                .Select(r => r.Source!.Reference).FirstOrDefaultAsync();
            if (owner is not null) return (409, $"This data already has an owning application ({owner}).");
        }
        return null;
    }

    public int Id { get; set; }
    public int SourceId { get; set; }
    public ConfigurationItem? Source { get; set; }
    public int TargetId { get; set; }
    public ConfigurationItem? Target { get; set; }
    [MaxLength(30)] public string Type { get; set; } = "Depends on";
}

public record ConfigurationItemDto(string Title, string? Description, string? Status,
    string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    string? CiType, string? Environment, string? Location, int? PerimeterId = null,
    string? IpAddress = null, string? MacAddress = null, string? OperatingSystem = null,
    string? AppCode = null, string? BusinessUnit = null,
    string? BusinessOwnerType = null, string? BusinessOwnerId = null, string? BusinessOwnerDisplayName = null,
    string? TechnicalOwnerType = null, string? TechnicalOwnerId = null, string? TechnicalOwnerDisplayName = null,
    string? Criticality = null, int? RtoHours = null, int? RpoHours = null,
    bool GdprSensitive = false, bool Nis2Scope = false, string? AppLifecycle = null,
    string? Vendor = null, string? Model = null, string? SerialNumber = null,
    DateTime? PurchaseDate = null, DateTime? WarrantyExpiry = null, DateTime? EndOfSupport = null,
    Dictionary<string, string?>? Attributes = null) : IRecordDto;

/// <summary>CFG-30: CSV file to import and receiving perimeter.</summary>
public record CiImportDto(string? Csv, int? PerimeterId = null);

public record CiRelationshipDto(string TargetReference, string Type);

/// <summary>CAR-17: restore test of a CI, recorded by its owner or a manager.</summary>
public class RestorationTest
{
    public static readonly string[] Results = ["Successful", "Failed"];
    public int Id { get; set; }
    public int ConfigurationItemId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public ConfigurationItem? ConfigurationItem { get; set; }
    /// <summary>Day of the test (midnight UTC, like the other dates without a time).</summary>
    public DateTime TestedOn { get; set; }
    [MaxLength(10)] public string Result { get; set; } = "Successful";
    [MaxLength(1000)] public string Comment { get; set; } = "";
    [MaxLength(200)] public string RecordedBy { get; set; } = "";
    [MaxLength(250)] public string RecordedByDisplayName { get; set; } = "";
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>CAR-15: rebuild record entered.</summary>
public record ReconstructionDto(decimal? RebuildHours, string? RecoverySite, int? ProcedureArticleId,
    string? Automation, string? AutomationTool, string? Confidence);

/// <summary>CAR-17: restore test entered.</summary>
public record RestorationTestDto(DateTime? TestedOn, string? Result, string? Comment);
