using System.Net;
using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// Rules of a CI, common to its entry (register) and to its creation or update from the staging
/// area (CFG-40): a CI that comes from discovery obeys the same checks.
/// </summary>
public static class CiRules
{
    /// <summary>Mapping between the application life cycle and the CI status (CFG-48, § 4.3).</summary>
    public static readonly Dictionary<string, string[]> LifecycleByStatus = new()
    {
        ["Scheduled"] = ["Study", "Development", "Accreditation"],
        ["In service"] = ["In production", "Deprecated"],
        ["Out of service"] = ["In production", "Deprecated"],
        ["Retired"] = ["Retired"],
    };

    /// <summary>Default application life cycle of a status (alignment when only the status changes).</summary>
    private static string DefaultLifecycle(string status) => LifecycleByStatus.GetValueOrDefault(status, ["Study"])[0];

    /// <summary>
    /// Copies the fields specific to the CI: error message (400) or null. <paramref name="status"/> is
    /// the target status (that of creation, or the new status requested).
    /// </summary>
    public static string? Apply(ConfigurationItem e, ConfigurationItemDto dto, string status)
    {
        var error = Allowed.Check("CI type", dto.CiType, ConfigurationItem.Types)
                    ?? Allowed.Check("Environment", dto.Environment, ConfigurationItem.Environments)
                    ?? Allowed.Check("Criticality", Blank(dto.Criticality), ConfigurationItem.Criticalities, optional: true)
                    ?? Allowed.Check("Application lifecycle", Blank(dto.AppLifecycle), ConfigurationItem.AppLifecycles, optional: true)
                    ?? Allowed.Check("Business owner type", Blank(dto.BusinessOwnerType), ["User", "Group"], optional: true)
                    ?? Allowed.Check("IT owner type", Blank(dto.TechnicalOwnerType), ["User", "Group"], optional: true);
        if (error is not null) return error;
        if (dto.RtoHours < 0 || dto.RpoHours < 0) return "RTO and RPO are positive durations, in hours.";

        var ip = Blank(dto.IpAddress);
        if (ip is not null && !IPAddress.TryParse(ip, out _)) return $"Invalid IP address: “{ip}”.";
        var mac = Blank(dto.MacAddress);
        string? normalizedMac = null;
        if (mac is not null && (normalizedMac = NormalizeMac(mac)) is null)
            return $"Invalid MAC address: “{mac}” (expected: six hexadecimal bytes, e.g. 00:1A:2B:3C:4D:5E).";

        var previousStatus = e.Status;
        var previousLifecycle = e.AppLifecycle;
        e.CiType = dto.CiType!; e.Environment = dto.Environment!;
        e.Location = dto.Location?.Trim() ?? "";
        e.IpAddress = ip; e.MacAddress = normalizedMac; e.OperatingSystem = Blank(dto.OperatingSystem);

        var app = e.CiType == "Application";
        e.AppCode = app ? Blank(dto.AppCode)?.ToUpperInvariant() : null;
        e.BusinessUnit = app ? Blank(dto.BusinessUnit) : null;
        (e.BusinessOwnerType, e.BusinessOwnerId, e.BusinessOwnerDisplayName) =
            app ? Person(dto.BusinessOwnerType, dto.BusinessOwnerId, dto.BusinessOwnerDisplayName) : (null, null, null);
        (e.TechnicalOwnerType, e.TechnicalOwnerId, e.TechnicalOwnerDisplayName) =
            app ? Person(dto.TechnicalOwnerType, dto.TechnicalOwnerId, dto.TechnicalOwnerDisplayName) : (null, null, null);
        e.Criticality = app ? Blank(dto.Criticality) : null;
        // CAR-02: an application and a data set carry an RTO, an RPO and the GDPR sensitivity.
        var continuity = ConfigurationItem.ContinuityTypes.Contains(e.CiType);
        e.RtoHours = continuity ? dto.RtoHours : null;
        e.RpoHours = continuity ? dto.RpoHours : null;
        e.GdprSensitive = continuity && dto.GdprSensitive;
        e.Nis2Scope = app && dto.Nis2Scope;
        // CFG-48: without a life cycle entered, that of the status; when only the status changes, the life cycle follows.
        var lifecycle = app ? Blank(dto.AppLifecycle) : null;
        if (app && (lifecycle is null
                    || (status != previousStatus && lifecycle == previousLifecycle && !Compatible(lifecycle, status))))
            lifecycle = DefaultLifecycle(status);
        e.AppLifecycle = lifecycle;

        var hardware = ConfigurationItem.HardwareTypes.Contains(e.CiType);
        e.Vendor = hardware ? Blank(dto.Vendor) : null;
        e.Model = hardware ? Blank(dto.Model) : null;
        e.SerialNumber = hardware ? Blank(dto.SerialNumber) : null;
        e.PurchaseDate = hardware ? Dates.Utc(dto.PurchaseDate) : null;
        e.WarrantyExpiry = hardware ? Dates.Utc(dto.WarrantyExpiry) : null;
        e.EndOfSupport = hardware ? Dates.Utc(dto.EndOfSupport) : null;

        // CFG-16: attributes of the type; absent from the input, they are kept (except those a new type does not define).
        if (dto.Attributes is null) e.Attributes = CiAttributes.Keep(e.CiType, e.Attributes);
        else
        {
            var (attrError, values) = CiAttributes.Check(e.CiType, dto.Attributes);
            if (attrError is not null) return attrError;
            e.Attributes = values;
        }
        return null;
    }

    private static bool Compatible(string lifecycle, string status) =>
        LifecycleByStatus.GetValueOrDefault(status, []).Contains(lifecycle);

    /// <summary>
    /// Conditions of a status specific to the CI: CFG-11 (owner), CFG-43 (application portfolio),
    /// CFG-44 (hardware assets), CFG-48 (application life cycle). Message (400) or null.
    /// </summary>
    public static string? CheckStatus(ConfigurationItem e, string status)
    {
        if (status == "In service" && string.IsNullOrWhiteSpace(e.OwnerId))
            return "Appoint an owner: it is required for a CI in service.";

        var operating = ConfigurationItem.InOperation.Contains(status);
        if (e.CiType == "Application")
        {
            if (e.AppLifecycle is { } lc && !Compatible(lc, status))
                return $"Application lifecycle “{lc}” incompatible with the status “{status}”: "
                       + string.Join(", ", LifecycleByStatus[status].Select(s => $"“{s}”")) + ".";
            if (operating)
            {
                var missing = new List<string>();
                if (e.AppCode is null) missing.Add("application code");
                if (e.BusinessUnit is null) missing.Add("user department");
                if (e.BusinessOwnerId is null) missing.Add("business owner");
                if (e.TechnicalOwnerId is null) missing.Add("IT owner");
                if (e.Criticality is null) missing.Add("criticality");
                if (missing.Count > 0)
                    return $"An application that is {status.ToLowerInvariant()} carries its {string.Join(", ", missing)} (CFG-43).";
            }
        }
        if (operating && ConfigurationItem.PhysicalTypes.Contains(e.CiType))
        {
            var missing = new List<string>();
            if (e.Vendor is null) missing.Add("vendor");
            if (e.SerialNumber is null) missing.Add("serial number");
            if (string.IsNullOrWhiteSpace(e.Location)) missing.Add("emplacement");
            if (missing.Count > 0)
                return $"A {e.CiType.ToLowerInvariant()} device that is {status.ToLowerInvariant()} carries its {string.Join(", ", missing)} (CFG-44).";
        }
        return null;
    }

    /// <summary>
    /// Duplicates forbidden between non-retired CIs (409): same name in an environment (CFG-17),
    /// same application code (CFG-43), same serial number (CFG-44).
    /// </summary>
    public static async Task<string?> ConflictAsync(AppDbContext db, ConfigurationItem e)
    {
        if (e.Status == "Retired") return null;
        var others = db.ConfigurationItems.AsNoTracking().Where(c => c.Id != e.Id && c.Status != "Retired");
        var name = e.Title.ToLower();
        var twin = await others.Where(c => c.Environment == e.Environment && c.Title.ToLower() == name)
            .Select(c => c.Reference).FirstOrDefaultAsync();
        if (twin is not null) return $"A CI “{e.Title}” already exists in {e.Environment} ({twin}).";
        if (e.AppCode is { } code)
        {
            var same = await others.Where(c => c.AppCode == code).Select(c => c.Reference).FirstOrDefaultAsync();
            if (same is not null) return $"The application code “{code}” is already carried by {same}.";
        }
        if (e.SerialNumber is { } serial)
        {
            var key = serial.ToLower();
            var same = await others.Where(c => c.SerialNumber != null && c.SerialNumber.ToLower() == key)
                .Select(c => c.Reference).FirstOrDefaultAsync();
            if (same is not null) return $"The serial number “{serial}” is already carried by {same}.";
        }
        return null;
    }

    /// <summary>MAC address in the 00:1A:2B:3C:4D:5E format, or null if the input is not one.</summary>
    public static string? NormalizeMac(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var hex = new string(raw.Where(Uri.IsHexDigit).ToArray());
        var separators = raw.Count(ch => !Uri.IsHexDigit(ch));
        if (hex.Length != 12 || separators is not (0 or 2 or 5)) return null;
        return string.Join(":", Enumerable.Range(0, 6).Select(i => hex.Substring(i * 2, 2))).ToUpperInvariant();
    }

    /// <summary>Valid IPv4 or IPv6 address, in its canonical form; null otherwise.</summary>
    public static string? NormalizeIp(string? raw) =>
        IPAddress.TryParse(raw?.Trim(), out var ip) && ip.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6
            ? ip.ToString() : null;

    private static string? Blank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static (string?, string?, string?) Person(string? type, string? id, string? display) =>
        string.IsNullOrWhiteSpace(id) ? (null, null, null) : (Blank(type) ?? "User", id.Trim(), Blank(display) ?? id.Trim());
}
