using System.ComponentModel.DataAnnotations;

namespace SAloha.Api.Core.Organisation;

/// <summary>
/// ORG-01 to ORG-18: settings of the organisation, kept by the Admin in Administration › Organisation (ADR-0029). A
/// single row (<c>Id</c> = 1), like mail (ADM-60): the identity (name, message, contact; the logos separately,
/// <see cref="OrganisationLogo"/>) and the time.
/// </summary>
public class OrganisationSettings
{
    public int Id { get; set; } = 1;
    /// <summary>ORG-03: name of the organisation; empty, the interface says "S-Aloha" (ORG-02).</summary>
    [MaxLength(100)] public string Name { get; set; } = "";
    /// <summary>ORG-03: short name (tab title, email subject); empty, the name.</summary>
    [MaxLength(20)] public string ShortName { get; set; } = "";
    /// <summary>ORG-06: message of the sign-in page, plain text.</summary>
    [MaxLength(300)] public string LoginMessage { get; set; } = "";
    /// <summary>ORG-06: support contact (email, phone, http(s) link), each optional.</summary>
    [MaxLength(200)] public string SupportEmail { get; set; } = "";
    [MaxLength(40)] public string SupportPhone { get; set; } = "";
    [MaxLength(300)] public string SupportUrl { get; set; } = "";
    /// <summary>ORG-10: time zone of the organisation, IANA name ("Europe/Paris").</summary>
    [MaxLength(64)] public string TimeZone { get; set; } = OrganisationClock.DefaultZone;
    /// <summary>ORG-16: working calendar offered to a new service (same formats as SLM-14).</summary>
    [MaxLength(20)] public string DefaultWorkingDays { get; set; } = "";
    [MaxLength(5)] public string? DefaultOpeningTime { get; set; }
    [MaxLength(5)] public string? DefaultClosingTime { get; set; }
    [MaxLength(2000)] public string DefaultHolidays { get; set; } = "";
    /// <summary>ORG-18: sending time of the daily email summary, "HH:mm", organisation time.</summary>
    [MaxLength(5)] public string DigestTime { get; set; } = "07:30";
    public DateTime? UpdatedAt { get; set; }
    [MaxLength(200)] public string? UpdatedBy { get; set; }
}

/// <summary>
/// ORG-05: a logo of the organisation, for the light or the dark theme (<see cref="Theme"/>). Kept in the database, not
/// in the S3 storage, which is optional; served by the API with its type, checked on the file's signature.
/// </summary>
public class OrganisationLogo
{
    public const string Light = "light", Dark = "dark";
    public static readonly string[] Themes = [Light, Dark];

    [MaxLength(6)] public string Theme { get; set; } = Light;
    public byte[] Content { get; set; } = [];
    /// <summary><c>image/png</c> or <c>image/webp</c>, read from the signature, never from the file name.</summary>
    [MaxLength(20)] public string ContentType { get; set; } = "";
    /// <summary>Hash (SHA-256, 16 characters): the version of the logo, for the browser's cache.</summary>
    [MaxLength(16)] public string Hash { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
    public DateTime UpdatedAt { get; set; }
    [MaxLength(200)] public string UpdatedBy { get; set; } = "";
}

/// <summary>
/// Input of the Admin (Administration › Organisation). An absent field (null) stays unchanged: the "Identity" card
/// and the "Time" card are each saved separately; an empty value clears an optional field.
/// </summary>
public record OrganisationSettingsDto(string? TimeZone, string? DefaultWorkingDays, string? DefaultOpeningTime,
    string? DefaultClosingTime, string? DefaultHolidays, string? DigestTime,
    string? Name = null, string? ShortName = null, string? LoginMessage = null,
    string? SupportEmail = null, string? SupportPhone = null, string? SupportUrl = null);

/// <summary>Presence and version (hash) of the two logos; null: no logo.</summary>
public record OrganisationLogosView(string? Light, string? Dark);

/// <summary>ORG-06: support contact; an empty value is not shown.</summary>
public record OrganisationSupportView(string Email, string Phone, string Url);

/// <summary>The settings as the Admin sees them, with the organisation's time at the moment of reading.</summary>
public record OrganisationSettingsView(string TimeZone, string DefaultWorkingDays, string? DefaultOpeningTime,
    string? DefaultClosingTime, string DefaultHolidays, string DigestTime, DateTime LocalNow, string? Problem,
    DateTime? UpdatedAt, string? UpdatedBy, string Name = "", string ShortName = "", string LoginMessage = "",
    OrganisationSupportView? Support = null, OrganisationLogosView? Logos = null);

/// <summary>
/// ORG-07: what can be read without sign-in (sign-in page, mobile application) — the name, the short name (failing
/// that, the name), the message, the support contact, the presence and version of the logos, and the time zone; nothing else.
/// </summary>
public record OrganisationPublicView(string TimeZone, string Name, string ShortName, string LoginMessage,
    OrganisationSupportView Support, OrganisationLogosView Logos);

/// <summary>ORG-16: default working calendar, read by the form of a new service.</summary>
public record OrganisationCalendarView(string TimeZone, string WorkingDays, string? OpeningTime, string? ClosingTime, string Holidays);
