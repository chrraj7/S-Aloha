using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

/// <summary>
/// Agent d'inventaire (CFG-58 à CFG-62, ADR-0026) : secrets, version de l'API, et traduction
/// d'un rapport en observation du sas, comme celles des collecteurs SSH et WinRM.
/// </summary>
public static class AgentReports
{
    public const string Source = "Agent";
    public const int MinIntervalHours = 1, MaxIntervalHours = 168, DefaultIntervalHours = 24;
    public const int MaxReportBytes = 1024 * 1024;
    public const int MaxSoftware = 5000;
    public static readonly TimeSpan MinReportGap = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan SilentAfter = TimeSpan.FromDays(30);

    /// <summary>Nouveau secret : préfixe et 32 octets aléatoires en base64url.</summary>
    public static string NewSecret(string prefix) =>
        prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string HashOf(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>Comparaison en temps constant de deux empreintes hexadécimales.</summary>
    public static bool SameHash(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    /// <summary>Version de l'API (sans le commit), celle que les agents doivent rattraper.</summary>
    public static readonly string ApiVersion =
        (Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "")
        .Split('+')[0];

    /// <summary>CFG-62 : agent d'une version antérieure à celle de l'API (versions lisibles seulement).</summary>
    public static bool Outdated(string? agentVersion, string apiVersion)
    {
        static Version? Parse(string? v) => Version.TryParse((v ?? "").Split('-', '+')[0].TrimStart('v'), out var x) ? x : null;
        return Parse(agentVersion) is { } a && Parse(apiVersion) is { } api && a < api;
    }

    /// <summary>
    /// CFG-62 : motif de relance d'un agent non révoqué — en attente d'accord (CFG-59), silencieux depuis plus de 30 jours
    /// (depuis son enrôlement s'il n'a jamais rapporté), ou d'une version antérieure à l'API.
    /// </summary>
    public static string? FollowUp(DiscoveryAgent a, DateTime now)
    {
        if (a.RevokedAt is not null) return null;
        // CFG-59 : une identité en attente ne peut pas rapporter (429) ; son silence n'est que l'attente de l'accord.
        if (a.PendingSince is not null) return "En attente d'accord : nom déjà connu du périmètre";
        var silent = now - (a.LastReportAt ?? a.EnrolledAt);
        if (silent > SilentAfter)
            return a.LastReportAt is null ? $"Aucun rapport depuis l'enrôlement, il y a {(int)silent.TotalDays} jours"
                : $"Silencieux depuis {(int)silent.TotalDays} jours";
        return Outdated(a.AgentVersion, ApiVersion) ? $"Version {a.AgentVersion}, antérieure à celle de l'API ({ApiVersion})" : null;
    }

    /// <summary>
    /// CFG-60 : observation du sas tirée du rapport — nom complet, adresse et MAC de la première
    /// interface qui porte une IPv4 hors boucle locale, système, type, constructeur, modèle,
    /// numéro de série, interfaces, logiciels (5 000 au plus) et services actifs.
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
            "server" or "serveur" => "Serveur",
            "workstation" or "poste de travail" => "Poste de travail",
            _ => "Autre",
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
/// CFG-59 : au plus 10 enrôlements refusés par minute et par adresse ; au-delà, 429 jusqu'à la
/// fin de la minute. Les enrôlements réussis ne comptent pas : un déploiement en masse passe.
/// Derrière un proxy, l'adresse vue est celle du proxy.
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
        // Les fenêtres passées ne servent plus : la table ne grossit pas sans fin.
        if (Seen.Count > 10_000)
            foreach (var old in Seen.Where(x => x.Value.Window < Minute(now)).Select(x => x.Key).ToList()) Seen.TryRemove(old, out _);
        Seen.AddOrUpdate(address, (Minute(now), 1), (_, s) => s.Window == Minute(now) ? (s.Window, s.Failures + 1) : (Minute(now), 1));
    }

    /// <summary>Efface les compteurs (tests).</summary>
    public static void Reset() => Seen.Clear();
}
