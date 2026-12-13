using System.ComponentModel.DataAnnotations;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// Discovered asset (CFG-40): waits in the staging area to be reconciled with a CI, or excluded.
/// The same device seen by several sources (IP sweep, directory, SNMP) only appears once: its
/// observations are merged.
/// </summary>
public class DiscoveredAsset : IHasPerimeter
{
    public const string ToReconcile = "To reconcile";
    public const string Reconciled = "Reconciled";
    public const string Ignored = "Ignored";
    public const string InConflict = "In conflict";
    public static readonly string[] Statuses = [ToReconcile, InConflict, Reconciled, Ignored];
    /// <summary>Statuses that wait for a manager's decision.</summary>
    public static readonly string[] Open = [ToReconcile, InConflict];

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;

    [MaxLength(45)] public string? IpAddress { get; set; }
    [MaxLength(17)] public string? MacAddress { get; set; }
    [MaxLength(200)] public string? Hostname { get; set; }
    [MaxLength(100)] public string? SerialNumber { get; set; }
    [MaxLength(100)] public string? Vendor { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(150)] public string? DetectedOs { get; set; }
    /// <summary>Deduced CI type (values of <see cref="ConfigurationItem.Types"/>).</summary>
    [MaxLength(30)] public string DetectedType { get; set; } = "Other";
    [MaxLength(150)] public string? Location { get; set; }
    [MaxLength(250)] public string? OpenPorts { get; set; }
    /// <summary>CFG-49: banners read on the open ports, one per line ("22 SSH-2.0-OpenSSH_9.6").</summary>
    [MaxLength(500)] public string? Banners { get; set; }
    /// <summary>CFG-51: interfaces read through SNMP (<c>ifTable</c>), one per line.</summary>
    [MaxLength(8000)] public string? Interfaces { get; set; }
    /// <summary>CFG-52: running services read through SSH (systemd), one per line.</summary>
    [MaxLength(8000)] public string? Services { get; set; }
    /// <summary>CFG-52: listening TCP ports outside the loopback, read through SSH ("22,80,5432").</summary>
    [MaxLength(250)] public string? ListeningPorts { get; set; }
    /// <summary>CFG-52: installed software, read through SSH; replaced at each inventory.</summary>
    public List<DiscoveredSoftware> Software { get; set; } = [];
    /// <summary>Sources that saw it, separated by commas (IpSweep, Snmp, ActiveDirectory).</summary>
    [MaxLength(100)] public string Sources { get; set; } = "";
    /// <summary>Computer account present in the directory (CFG-42).</summary>
    public bool InDirectory { get; set; }
    public string? RawData { get; set; }

    [MaxLength(30)] public string Status { get; set; } = ToReconcile;
    /// <summary>Score of the best reconciliation (0 to 100, CFG-41).</summary>
    public int ConfidenceScore { get; set; }
    /// <summary>Criterion of the reconciliation: SerialNumber, MacAddress, Hostname, IpAddress or None.</summary>
    [MaxLength(20)] public string MatchRule { get; set; } = "None";
    /// <summary>Suggested action: UpdateExisting, Conflict or CreateNew (CFG-41).</summary>
    [MaxLength(20)] public string SuggestedAction { get; set; } = "CreateNew";
    [MaxLength(300)] public string? ConflictReason { get; set; }

    /// <summary>CI reconciled (Reconciled status) or proposed (to reconcile, in conflict).</summary>
    public int? MatchedCiId { get; set; }
    public ConfigurationItem? MatchedCi { get; set; }
    public int? JobId { get; set; }

    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReconciledAt { get; set; }
    [MaxLength(200)] public string? ReconciledBy { get; set; }

    /// <summary>
    /// CFG-42: unknown asset (shadow IT) — seen on the network, without a computer account in the
    /// directory or a reconciled CI, and not handled yet.
    /// </summary>
    public bool Unknown => !InDirectory && MatchedCiId is null && Open.Contains(Status);
}

/// <summary>Discovery task: target, scan frequency and window, vault credential (CFG-46).</summary>
public class DiscoveryJob : IHasPerimeter
{
    /// <summary>Available scan types; WinRM, hypervisors and agent were to come in phases 3 and 4 of workstream F13.</summary>
    public static readonly string[] ScanTypes = ["IpSweep", "Snmp", "ActiveDirectory", "Ssh", "Proxmox", "VCenter", "WinRm"];
    /// <summary>Types whose target is the URL of an API (hypervisors, CFG-54), not an IP range.</summary>
    public static readonly string[] ApiScanTypes = ["Proxmox", "VCenter"];
    public const string NeverRun = "Never run";
    public const string Queued = "Queued";
    public const string Running = "In progress";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string DefaultPorts = "22,80,443,135,445,3389,5985,9100";

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;

    [MaxLength(150)] public string Name { get; set; } = "";
    /// <summary>CIDR range or IP address (sweep, SNMP); optional BaseDN (directory).</summary>
    [MaxLength(250)] public string TargetRange { get; set; } = "";
    [MaxLength(30)] public string ScanType { get; set; } = "IpSweep";
    [MaxLength(250)] public string PortList { get; set; } = DefaultPorts;
    /// <summary>Automatic launch every N hours; 0: manual launch only.</summary>
    public int FrequencyHours { get; set; } = 24;
    /// <summary>CMA-08: at the end of the task, the assisted CMDB (enabled) helps reconcile the assets it leaves in the staging area.</summary>
    public bool AssistedCmdb { get; set; }
    /// <summary>Scan window, in the organisation's local time; without a window, at any time.</summary>
    public TimeOnly? WindowStart { get; set; } = new(20, 0);
    public TimeOnly? WindowEnd { get; set; } = new(6, 0);

    public int? CredentialId { get; set; }
    public DiscoveryCredential? Credential { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime? LastRunAt { get; set; }
    [MaxLength(30)] public string LastStatus { get; set; } = NeverRun;
    [MaxLength(500)] public string? LastError { get; set; }
    public int? LastFoundCount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
}

/// <summary>
/// Vault credential (CFG-45): SNMP community, domain account… The secret is encrypted at rest
/// and is never returned by the API.
/// </summary>
public class DiscoveryCredential : IHasPerimeter
{
    /// <summary>Types usable by the current collectors; SSH keys and cloud APIs will come with their collectors.</summary>
    public static readonly string[] Types = ["SnmpV2c", "SnmpV3", "WindowsDomain", "Ssh", "ProxmoxToken", "VCenter"];

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;

    [MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(30)] public string CredentialType { get; set; } = "SnmpV2c";
    [MaxLength(150)] public string? Username { get; set; }
    [MaxLength(150)] public string? Domain { get; set; }
    /// <summary>SNMP v3 (CFG-51): authentication protocol (<see cref="Discovery.SnmpAccess.AuthProtocols"/>).</summary>
    [MaxLength(10)] public string? AuthProtocol { get; set; }
    /// <summary>SNMP v3: privacy protocol (<see cref="Discovery.SnmpAccess.PrivProtocols"/>); None: authentication only.</summary>
    [MaxLength(10)] public string? PrivProtocol { get; set; }
    public string EncryptedSecret { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
    public DateTime? SecretChangedAt { get; set; }
}

/// <summary>Software installed on a discovered asset (CFG-52): system package and its version.</summary>
public class DiscoveredSoftware
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(100)] public string? Version { get; set; }
}

/// <summary>
/// CFG-53: SSH host key, or TLS certificate of a hypervisor API that the certification authority
/// does not vouch for (CFG-54), kept at first contact. A different key afterwards is refused
/// before any credential is sent, and waits in <see cref="PendingFingerprint"/> for the Admin
/// to accept it.
/// </summary>
public class SshHostKey : IHasPerimeter
{
    public const string Ssh = "ssh", Tls = "tls";

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;
    /// <summary>ssh (host key) or tls (certificate of a hypervisor API).</summary>
    [MaxLength(10)] public string Protocol { get; set; } = Ssh;
    [MaxLength(45)] public string Host { get; set; } = "";
    public int Port { get; set; } = 22;
    [MaxLength(50)] public string Algorithm { get; set; } = "";
    /// <summary>SHA-256 fingerprint (base64, like <c>ssh-keygen -l</c>).</summary>
    [MaxLength(100)] public string Fingerprint { get; set; } = "";
    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    [MaxLength(50)] public string? PendingAlgorithm { get; set; }
    [MaxLength(100)] public string? PendingFingerprint { get; set; }
    public DateTime? PendingSeenAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    [MaxLength(100)] public string? AcceptedBy { get; set; }
}

/// <summary>
/// CFG-53, F15 finding 75: a changed host key or certificate, flagged in the console's "Urgent"
/// and as a notification. Neither is a record: the row leads to the keys tab of discovery.
/// </summary>
public static class HostKeyChange
{
    public const string Type = "host-key";
    public const string Page = "settings/discovery?tab=ssh";
    public static string Reference(SshHostKey k) => $"{k.Host}:{k.Port}";
    public static string Title(SshHostKey k) => k.Protocol == SshHostKey.Tls ? "Hypervisor certificate changed" : "SSH host key changed";
    /// <summary>Carries the new fingerprint: another fingerprint later is another event.</summary>
    public static string Event(SshHostKey k) => $"Connection refused, new fingerprint {k.PendingFingerprint} to check";
}

/// <summary>
/// CFG-55: relationship deduced by discovery between two staging assets ("hypervisor Hosts VM").
/// Never created alone in the CMDB: the manager accepts it, once both assets are reconciled
/// with their CIs, or sets it aside (it is then no longer proposed).
/// </summary>
public class RelationProposal : IHasPerimeter
{
    public const string Proposed = "Proposed", Accepted = "Accepted", Dismissed = "Dismissed";
    public static readonly string[] Statuses = [Proposed, Accepted, Dismissed];

    public int Id { get; set; }
    public int PerimeterId { get; set; } = Perimeter.DefaultId;
    public int SourceAssetId { get; set; }
    public DiscoveredAsset? SourceAsset { get; set; }
    public int TargetAssetId { get; set; }
    public DiscoveredAsset? TargetAsset { get; set; }
    /// <summary>Relationship type of the CMDB (<see cref="CiRelationship.Types"/>).</summary>
    [MaxLength(30)] public string Type { get; set; } = "Hosts";
    [MaxLength(300)] public string Reason { get; set; } = "";
    [MaxLength(20)] public string Status { get; set; } = Proposed;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }
    [MaxLength(200)] public string? DecidedBy { get; set; }
    public int? RelationId { get; set; }
}

/// <summary>
/// End of support of a product (CFG-47): a CI whose system (or manufacturer and model) contains
/// <see cref="Product"/> is at end of support from <see cref="EndOfSupport"/>.
/// Shared reference data, kept by the managers.
/// </summary>
public class EndOfLifeRule
{
    public int Id { get; set; }
    [MaxLength(150)] public string Product { get; set; } = "";
    public DateTime EndOfSupport { get; set; }
    [MaxLength(300)] public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(100)] public string CreatedBy { get; set; } = "";
}

public record ReconcileAssetDto(string Action, int? TargetCiId = null, ConfigurationItemDto? Ci = null);

public record DiscoveryJobDto(
    string Name, string ScanType, string? TargetRange, string? PortList, int? CredentialId,
    int FrequencyHours = 24, string? WindowStart = "20:00", string? WindowEnd = "06:00",
    bool IsActive = true, int? PerimeterId = null, bool AssistedCmdb = false);

/// <summary>
/// Vault credential; in SNMP v3, <see cref="Secret"/> is the authentication passphrase and
/// <see cref="PrivacySecret"/> the privacy one; in SSH, <see cref="Secret"/> is the password, or
/// <see cref="PrivateKey"/> the private key (OpenSSH or PEM) and <see cref="KeyPassphrase"/> its passphrase.
/// </summary>
public record DiscoveryCredentialDto(
    string Name, string CredentialType, string? Username, string? Domain, string? Secret, int? PerimeterId = null,
    string? AuthProtocol = null, string? PrivProtocol = null, string? PrivacySecret = null,
    string? PrivateKey = null, string? KeyPassphrase = null);

public record EndOfLifeRuleDto(string Product, DateTime? EndOfSupport, string? Notes);
