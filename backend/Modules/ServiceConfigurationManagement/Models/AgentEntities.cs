using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// CFG-58: enrolment token of the inventory agents of a perimeter. Shown only once, kept
/// hashed; it only opens enrolment, never the submission of a report (ADR-0026).
/// </summary>
public class AgentEnrollmentToken : IHasPerimeter
{
    public const string Prefix = "sae_";
    public const string Active = "Active", Expired = "Expired", Exhausted = "Exhausted", Revoked = "Revoked";

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;
    [MaxLength(100)] public string Name { get; set; } = "";
    /// <summary>SHA-256 of the token, in hexadecimal.</summary>
    [MaxLength(64)] public string Hash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public int MaxUses { get; set; } = 100;
    public int Uses { get; set; }
    public DateTime? RevokedAt { get; set; }
    [MaxLength(200)] public string? RevokedBy { get; set; }
    [MaxLength(200)] public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string State(DateTime now) =>
        RevokedAt is not null ? Revoked : ExpiresAt <= now ? Expired : Uses >= MaxUses ? Exhausted : Active;
}

/// <summary>
/// CFG-59 to CFG-62: identity of an inventory agent, obtained once against an enrolment token;
/// its secret, kept hashed, is only used to submit the workstation's reports.
/// </summary>
public class DiscoveryAgent : IHasPerimeter
{
    public const string SecretPrefix = "saa_";

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;
    [MaxLength(200)] public string Hostname { get; set; } = "";
    [MaxLength(150)] public string? OperatingSystem { get; set; }
    [MaxLength(30)] public string? AgentVersion { get; set; }
    [MaxLength(64)] public string SecretHash { get; set; } = "";
    public int TokenId { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastReportAt { get; set; }
    /// <summary>Staging asset fed by its reports.</summary>
    public int? AssetId { get; set; }
    public DateTime? RevokedAt { get; set; }
    [MaxLength(200)] public string? RevokedBy { get; set; }
}

public record AgentTokenDto(string? Name, int? PerimeterId, int? ValidityDays, int? MaxUses);
public record AgentEnrollDto(string? Token, string? Hostname, string? OperatingSystem, string? AgentVersion);
public record AgentIntervalDto(int PerimeterId, int IntervalHours);

/// <summary>CFG-60: inventory report of a workstation, submitted by its agent.</summary>
public record AgentReportDto(
    string? Hostname, string? Fqdn, string? Domain, string? OperatingSystem, string? OsVersion, string? Kind,
    string? Manufacturer, string? Model, string? SerialNumber,
    List<AgentInterfaceDto>? Interfaces, List<AgentSoftwareDto>? Software, List<string>? Services, string? AgentVersion);

public record AgentInterfaceDto(string? Name, string? Mac, List<string>? Addresses);
public record AgentSoftwareDto(string? Name, string? Version);
