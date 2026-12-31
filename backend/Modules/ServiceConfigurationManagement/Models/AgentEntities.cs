using System.ComponentModel.DataAnnotations;
using Tafarina.Api.Core.Perimeters;

namespace Tafarina.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// CFG-58 : jeton d'enrôlement des agents d'inventaire d'un périmètre. Affiché une seule fois,
/// conservé haché ; il n'ouvre que l'enrôlement, jamais le dépôt d'un rapport (ADR-0026).
/// </summary>
public class AgentEnrollmentToken : IHasPerimeter
{
    public const string Prefix = "sae_";
    public const string Active = "Actif", Expired = "Expiré", Exhausted = "Épuisé", Revoked = "Révoqué";

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;
    [MaxLength(100)] public string Name { get; set; } = "";
    /// <summary>SHA-256 du jeton, en hexadécimal.</summary>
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
/// CFG-59 à CFG-62 : identité d'un agent d'inventaire, obtenue une fois contre un jeton
/// d'enrôlement ; son secret, conservé haché, ne sert qu'à déposer les rapports du poste.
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
    /// <summary>Actif du sas de staging alimenté par ses rapports.</summary>
    public int? AssetId { get; set; }
    public DateTime? RevokedAt { get; set; }
    [MaxLength(200)] public string? RevokedBy { get; set; }
    /// <summary>
    /// CFG-59 : enrôlé sous le nom d'un équipement déjà connu du périmètre, l'agent attend l'accord
    /// d'un gestionnaire ; ses rapports reçoivent 429 jusque-là. Null : actif.
    /// </summary>
    public DateTime? PendingSince { get; set; }
    public DateTime? ApprovedAt { get; set; }
    [MaxLength(200)] public string? ApprovedBy { get; set; }
}

/// <summary>CFG-59 : identités en attente à accorder ensemble ; aucune ne l'est si l'une ne peut l'être.</summary>
public record AgentApprovalDto(List<int>? Ids);

public record AgentTokenDto(string? Name, int? PerimeterId, int? ValidityDays, int? MaxUses);
public record AgentEnrollDto(string? Token, string? Hostname, string? OperatingSystem, string? AgentVersion);
public record AgentIntervalDto(int PerimeterId, int IntervalHours);

/// <summary>CFG-60 : rapport d'inventaire d'un poste, déposé par son agent.</summary>
public record AgentReportDto(
    string? Hostname, string? Fqdn, string? Domain, string? OperatingSystem, string? OsVersion, string? Kind,
    string? Manufacturer, string? Model, string? SerialNumber,
    List<AgentInterfaceDto>? Interfaces, List<AgentSoftwareDto>? Software, List<string>? Services, string? AgentVersion);

public record AgentInterfaceDto(string? Name, string? Mac, List<string>? Addresses);
public record AgentSoftwareDto(string? Name, string? Version);
