using System.ComponentModel.DataAnnotations;

namespace SAloha.Api.Core.Platform;

/// <summary>
/// ADM-60: email sending server (SMTP), set by the Admin in the console (ADR-0020). A single row (<c>Id</c> = 1); the
/// password is encrypted by the vault.
/// </summary>
public class MailSettings
{
    public const string NoTls = "None", StartTls = "STARTTLS", Tls = "TLS";
    public static readonly string[] SecurityModes = [NoTls, StartTls, Tls];

    public int Id { get; set; } = 1;
    public bool Enabled { get; set; }
    [MaxLength(255)] public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    [MaxLength(10)] public string Security { get; set; } = StartTls;
    [MaxLength(255)] public string? Username { get; set; }
    public string? EncryptedPassword { get; set; }
    [MaxLength(255)] public string FromAddress { get; set; } = "";
    [MaxLength(100)] public string FromName { get; set; } = "S-Aloha";
    /// <summary>SOC-22: address of the interface (https://itsm.example.org), for the links in emails; empty: no link.</summary>
    [MaxLength(255)] public string PublicUrl { get; set; } = "";
    public DateTime? UpdatedAt { get; set; }
    [MaxLength(200)] public string? UpdatedBy { get; set; }
}

/// <summary>
/// ADM-61: S3-compatible object storage (Garage) of the attachments (ADR-0020). A single row; the secret key is
/// encrypted by the vault.
/// </summary>
public class StorageSettings
{
    public int Id { get; set; } = 1;
    public bool Enabled { get; set; }
    [MaxLength(255)] public string Endpoint { get; set; } = "";
    [MaxLength(50)] public string Region { get; set; } = "garage";
    [MaxLength(63)] public string Bucket { get; set; } = "";
    [MaxLength(128)] public string AccessKey { get; set; } = "";
    public string? EncryptedSecretKey { get; set; }
    /// <summary>Path-style addressing (<c>endpoint/bucket/key</c>), Garage's; otherwise by subdomain.</summary>
    public bool PathStyle { get; set; } = true;
    /// <summary>Maximum size of an attachment, in MB (SOC-25).</summary>
    public int MaxFileMb { get; set; } = 10;
    public DateTime? UpdatedAt { get; set; }
    [MaxLength(200)] public string? UpdatedBy { get; set; }
}

/// <summary>Input of the SMTP. <c>Password</c> absent: unchanged; empty: cleared.</summary>
public record MailSettingsDto(bool Enabled, string? Host, int Port, string? Security, string? Username, string? Password,
    string? FromAddress, string? FromName, string? PublicUrl = null);

/// <summary>The SMTP as the interface sees it: never the password, only whether it is saved.</summary>
public record MailSettingsView(bool Enabled, string Host, int Port, string Security, string? Username, bool HasPassword,
    string FromAddress, string FromName, DateTime? UpdatedAt, string? UpdatedBy, string PublicUrl = "")
{
    public static MailSettingsView From(MailSettings s) => new(s.Enabled, s.Host, s.Port, s.Security, s.Username,
        s.EncryptedPassword is not null, s.FromAddress, s.FromName, s.UpdatedAt, s.UpdatedBy, s.PublicUrl);
}

/// <summary>Input of the storage. <c>SecretKey</c> absent: unchanged; empty: cleared.</summary>
public record StorageSettingsDto(bool Enabled, string? Endpoint, string? Region, string? Bucket, string? AccessKey, string? SecretKey,
    bool PathStyle = true, int MaxFileMb = 10);

public record StorageSettingsView(bool Enabled, string Endpoint, string Region, string Bucket, string AccessKey, bool HasSecretKey,
    bool PathStyle, int MaxFileMb, DateTime? UpdatedAt, string? UpdatedBy)
{
    public static StorageSettingsView From(StorageSettings s) => new(s.Enabled, s.Endpoint, s.Region, s.Bucket, s.AccessKey,
        s.EncryptedSecretKey is not null, s.PathStyle, s.MaxFileMb, s.UpdatedAt, s.UpdatedBy);
}

/// <summary>Sending test: recipient of the test email.</summary>
public record MailTestDto(string To);

/// <summary>Result of a connection test: the error message, without a secret.</summary>
public record ConnectionTest(bool Ok, string Message);
