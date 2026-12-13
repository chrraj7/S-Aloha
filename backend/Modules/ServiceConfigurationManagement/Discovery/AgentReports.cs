using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

/// <summary>
/// Inventory agent (CFG-58 to CFG-62, ADR-0026): secrets, API version, and translation of a
/// report into a staging observation, like those of the SSH and WinRM collectors.
/// </summary>
public static class AgentReports
{
    public const string Source = "Agent";
    public const int MinIntervalHours = 1, MaxIntervalHours = 168, DefaultIntervalHours = 24;
    public const int MaxReportBytes = 1024 * 1024;
    public const int MaxSoftware = 5000;
    public static readonly TimeSpan MinReportGap = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan SilentAfter = TimeSpan.FromDays(30);

    /// <summary>New secret: prefix and 32 random bytes in base64url.</summary>
    public static string NewSecret(string prefix) =>
        prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string HashOf(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>Constant-time comparison of two hexadecimal hashes.</summary>
    public static bool SameHash(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    /// <summary>Version of the API (without the commit), the one agents must catch up with.</summary>
    public static readonly string ApiVersion =
        (Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "")
        .Split('+')[0];

    /// <summary>CFG-62: agent of a version older than the API's (readable versions only).</summary>
    public static bool Outdated(string? agentVersion, string apiVersion)
    {
        static Version? Parse(string? v) => Version.TryParse((v ?? "").Split('-', '+')[0].TrimStart('v'), out var x) ? x : null;
        return Parse(agentVersion) is { } a && Parse(apiVersion) is { } api && a < api;
    }

    /// <summary>
    /// CFG-62: follow-up reason for a non-revoked agent — silent for more than 30 days (since its
    /// enrolment if it has never reported), or of a version older than the API.
    /// </summary>
    public static string? FollowUp(DiscoveryAgent a, DateTime now)
    {
        if (a.RevokedAt is not null) return null;
        var silent = now - (a.LastReportAt ?? a.EnrolledAt);
        if (silent > SilentAfter)
            return a.LastReportAt is null ? $"No report since enrolment, {(int)silent.TotalDays} days ago"
                : $"Silent for {(int)silent.TotalDays} days";
        return Outdated(a.AgentVersion, ApiVersion) ? $"Version {a.AgentVersion}, older than the API's ({ApiVersion})" : null;
    }

    /// <summary>
    /// CFG-60: staging observation taken from the report — full name, address and MAC of the first
    /// interface that carries an IPv4 outside the loopback, system, type, manufacturer, model,
    /// serial number, interfaces, software (5,000 at most) and active services.
    /// </summary>
    public static Observation ToObservation(AgentReportDto r)
    {
        static string? Clean(string? v, int max)
        {
            v = v?.Trim();
            return string.IsNullOrEmpty(v) ? null : v.Length <= max ? v : v[..max];
        }
        var host = Clean(r.Hostname, 200);
        var domain = Clean(r.Domain, 150);
        var fqdn = Clean(r.Fqdn, 200) ?? (host is not null && domain is not null && !host.Contains('.') ? $"{host}.{domain}" : host);

        var interfaces = (r.Interfaces ?? []).Take(64).Select(i => (Name: Clean(i.Name, 100), Mac: Clean(i.Mac, 30),
            Addresses: (i.Addresses ?? []).Select(a => Clean(a, 45)).OfType<string>()
                .Where(a => IPAddress.TryParse(a, out _)).Take(16).ToList())).ToList();
        static bool Usable(string a) => IPAddress.Parse(a) is var ip && ip.AddressFamily == AddressFamily.InterNetwork
            && !IPAddress.IsLoopback(ip) && !a.StartsWith("169.254.");
        var main = interfaces.FirstOrDefault(i => i.Addresses.Any(Usable));
        var lines = interfaces.Select(i => string.Join(" · ", new[] { i.Name, i.Mac, i.Addresses.Count > 0 ? string.Join(", ", i.Addresses) : null }
            .Where(x => x is not null))).Where(l => l.Length > 0).ToList();

        var software = (r.Software ?? []).Select(s => (Name: Clean(s.Name, 200), Version: Clean(s.Version, 100)))
            .Where(s => s.Name is not null).DistinctBy(s => (s.Name, s.Version)).Take(MaxSoftware)
            .Select(s => new SoftwareItem(s.Name!, s.Version)).ToList();
        var services = (r.Services ?? []).Select(s => Clean(s, 200)).OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).Take(300).ToList();
        var os = Clean(string.Join(' ', new[] { r.OperatingSystem, r.OsVersion }.Where(x => !string.IsNullOrWhiteSpace(x))), 150);
        var kind = (r.Kind ?? "").Trim().ToLowerInvariant() switch
        {
            "server" or "serveur" => "Server",
            "workstation" or "poste de travail" => "Workstation",
            _ => "Other",
        };
        var vendor = Clean(r.Manufacturer, 150);
        return new Observation(Source,
            IpAddress: main.Addresses?.First(Usable), MacAddress: main.Mac, Hostname: fqdn,
            SerialNumber: Useful(Clean(r.SerialNumber, 100)), Vendor: vendor is null ? null : MacVendors.ShortName(vendor),
            Model: Useful(Clean(r.Model, 100)), Os: os, Type: kind,
            Interfaces: lines.Count > 0 ? string.Join("\n", lines) : null,
            Software: software, Services: services.Count > 0 ? string.Join("\n", services) : null);
    }

    private static readonly string[] Placeholders = ["0", "none", "default string", "to be filled by o.e.m.", "system serial number", "system product name"];
    private static string? Useful(string? v) => v is null || Placeholders.Contains(v.ToLowerInvariant()) ? null : v;
}

/// <summary>
/// CFG-59: at most 10 refused enrolments per minute and per address; beyond that, 429 until the
/// end of the minute. Successful enrolments do not count: a mass deployment goes through.
/// Behind a proxy, the address seen is the proxy's.
/// </summary>
public static class AgentEnrollGuard
{
    public const int MaxFailures = 10;
    private static readonly ConcurrentDictionary<string, (DateTime Window, int Failures)> Seen = new();

    private static DateTime Minute(DateTime now) => new(now.Ticks - now.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);

    public static bool Blocked(string address, DateTime now) =>
        Seen.TryGetValue(address, out var s) && s.Window == Minute(now) && s.Failures >= MaxFailures;

    public static void Failed(string address, DateTime now)
    {
        // Past windows are no longer used: the table does not grow forever.
        if (Seen.Count > 10_000)
            foreach (var old in Seen.Where(x => x.Value.Window < Minute(now)).Select(x => x.Key).ToList()) Seen.TryRemove(old, out _);
        Seen.AddOrUpdate(address, (Minute(now), 1), (_, s) => s.Window == Minute(now) ? (s.Window, s.Failures + 1) : (Minute(now), 1));
    }

    /// <summary>Clears the counters (tests).</summary>
    public static void Reset() => Seen.Clear();
}
