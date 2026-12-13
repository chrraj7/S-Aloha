using System.Net;
using System.Net.Sockets;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

/// <summary>What a collector saw of a device, before it enters the staging area.</summary>
public record Observation(
    string Source,
    string? IpAddress = null, string? MacAddress = null, string? Hostname = null,
    string? SerialNumber = null, string? Vendor = null, string? Model = null, string? Os = null,
    string Type = "Other", string? OpenPorts = null, string? Location = null,
    bool InDirectory = false, string? Raw = null, string? Banners = null, string? Interfaces = null,
    IReadOnlyList<SoftwareItem>? Software = null, string? Services = null, string? ListeningPorts = null,
    string? HostedBy = null, string? HostedReason = null, IReadOnlyList<Flow>? Flows = null);

/// <summary>
/// CFG-56: established TCP connection observed on a host. Outgoing: the host connects to the
/// peer's <see cref="Port"/> port; incoming: the peer connects to the host's <see cref="Port"/> port.
/// </summary>
public record Flow(bool Outbound, string PeerIp, int Port);

/// <summary>Installed software observed by a collector (CFG-52).</summary>
public record SoftwareItem(string Name, string? Version);

/// <summary>Task to run, with the decrypted secret of its credential (never logged).</summary>
public record CollectContext(DiscoveryJob Job, DiscoveryCredential? Credential, string? Secret, int MaxConcurrency);

/// <summary>Collector of a scan type (<see cref="DiscoveryJob.ScanTypes"/>).</summary>
public interface IDiscoveryCollector
{
    string ScanType { get; }
    Task<List<Observation>> CollectAsync(CollectContext context, CancellationToken ct);
}

/// <summary>
/// Range of a network scan: an IPv4 address, or a CIDR network of /24 at the widest
/// (CFG-46: 254 hosts at most per task, so as not to saturate the network).
/// </summary>
public static class IpRange
{
    public const int WidestPrefix = 24;

    public static string? Validate(string? range) => Parse(range, out var error) is null ? error : null;

    public static List<IPAddress>? Parse(string? range, out string? error)
    {
        error = null;
        var text = range?.Trim() ?? "";
        var parts = text.Split('/');
        if (!IPAddress.TryParse(parts[0], out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
        {
            error = $"Invalid range: “{text}” (expected: an IPv4 address or a CIDR network, e.g. 10.0.1.0/24).";
            return null;
        }
        if (parts.Length == 1) return [ip];
        if (parts.Length > 2 || !int.TryParse(parts[1], out var prefix) || prefix is < 0 or > 32)
        {
            error = $"Invalid mask: “{text}”.";
            return null;
        }
        if (prefix < WidestPrefix)
        {
            error = $"Range too wide: /{prefix}. Split it into networks of /{WidestPrefix} at most (254 hosts).";
            return null;
        }
        var b = ip.GetAddressBytes();
        var mask = prefix == 0 ? 0u : uint.MaxValue << (32 - prefix);
        var network = ((uint)b[0] << 24 | (uint)b[1] << 16 | (uint)b[2] << 8 | b[3]) & mask;
        var size = 1u << (32 - prefix);
        // Network and broadcast addresses excluded, except for /31 and /32.
        var (first, last) = size <= 2 ? (0u, size - 1) : (1u, size - 2);
        var list = new List<IPAddress>();
        for (var i = first; i <= last; i++)
        {
            var v = network + i;
            list.Add(new IPAddress(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }));
        }
        return list;
    }

    /// <summary>TCP ports probed: list "22,80,443"; error message or null.</summary>
    public static int[]? Ports(string? list, out string? error)
    {
        error = null;
        var items = (list ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var ports = new List<int>();
        foreach (var item in items)
        {
            if (!int.TryParse(item, out var p) || p is < 1 or > 65535)
            {
                error = $"Invalid port: “{item}” (1 to 65535).";
                return null;
            }
            if (!ports.Contains(p)) ports.Add(p);
        }
        if (ports.Count > 50) { error = "50 ports at most per job."; return null; }
        return [.. ports];
    }
}

/// <summary>CFG-49: reading of banners, reduced to a bounded line of printable text.</summary>
public static class Banner
{
    public const int MaxLength = 120;

    public static string? Clean(string? text)
    {
        if (text is null) return null;
        var printable = new string(text.Where(c => c >= ' ' && c < 127).ToArray()).Trim();
        return printable.Length == 0 ? null : printable.Length > MaxLength ? printable[..MaxLength] : printable;
    }

    /// <summary>Identification line of an SSH server (RFC 4253 § 4.2), or null.</summary>
    public static string? Ssh(string received)
    {
        var line = received.Split('\n').Select(l => l.TrimEnd('\r')).FirstOrDefault(l => l.StartsWith("SSH-", StringComparison.Ordinal));
        return Clean(line);
    }

    /// <summary>Value of the <c>Server</c> header of an HTTP response, or null.</summary>
    public static string? HttpServer(string received)
    {
        var lines = received.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        if (lines.Count == 0 || !lines[0].StartsWith("HTTP/", StringComparison.Ordinal)) return null;
        var header = lines.Skip(1).TakeWhile(l => l.Length > 0)
            .FirstOrDefault(l => l.StartsWith("Server:", StringComparison.OrdinalIgnoreCase));
        return Clean(header?["Server:".Length..]);
    }
}

/// <summary>Cautious deduction of the device type and the system, from the open ports and the TTL.</summary>
public static class Fingerprint
{
    public static (string Type, string? Os) FromPorts(IReadOnlyCollection<int> open, int? ttl)
    {
        if (open.Contains(9100) || open.Contains(515) || open.Contains(631)) return ("Other", "Printer (firmware)");
        var windows = open.Contains(135) || open.Contains(445) || open.Contains(5985);
        if (windows) return (open.Contains(3389) && !open.Contains(139) ? "Server" : "Workstation", "Microsoft Windows");
        if (open.Contains(22)) return ("Server", ttl is > 0 and <= 64 ? "Linux / Unix" : null);
        if (open.Contains(161) || open.Contains(23)) return ("Network", null);
        if (open.Contains(80) || open.Contains(443)) return ("Other", null);
        return ("Other", null);
    }

    /// <summary>
    /// CFG-49: details taken from the banners (port, text); each value is null when no banner gives
    /// it, and the ports then have the last word.
    /// </summary>
    public static (string? Vendor, string? Os, string? Type) FromBanners(IEnumerable<(int Port, string Text)> banners)
    {
        string? vendor = null, os = null, type = null;
        foreach (var (port, text) in banners)
        {
            var t = text.ToLowerInvariant();
            if (port == 22)
            {
                if (t.Contains("openssh_for_windows")) os = "Microsoft Windows";
                else if (t.Contains("ubuntu")) os = "Linux Ubuntu";
                else if (t.Contains("debian")) os = "Linux Debian";
                else if (t.Contains("raspbian")) os = "Linux Raspbian";
                else if (t.Contains("freebsd")) os = "FreeBSD";
                else if (t.Contains("cisco")) (vendor, type) = ("Cisco", "Network");
                else if (t.Contains("rosssh")) (vendor, os, type) = ("MikroTik", "RouterOS", "Network");
                else if (t.Contains("openssh")) os ??= "Linux / Unix";
            }
            else
            {
                if (t.StartsWith("microsoft-iis")) (os, type) = ("Microsoft Windows", "Server");
                else if (t.Contains("hp http server") || t.Contains("hp-chaisoe")) (vendor, os, type) = ("HP", "Printer (firmware)", "Other");
                else if (t.Contains("synology")) (vendor, type) = ("Synology", "Storage");
                else if (t.Contains("qnap")) (vendor, type) = ("QNAP", "Storage");
                else if (t.Contains("routeros") || t.Contains("mikrotik")) (vendor, os, type) = ("MikroTik", "RouterOS", "Network");
                else if (t.Contains("ubuntu")) os ??= "Linux Ubuntu";
                else if (t.Contains("debian")) os ??= "Linux Debian";
            }
        }
        return (vendor, os, type);
    }

    /// <summary>Manufacturer, model, system and type from the <c>sysDescr</c> string (MIB-II).</summary>
    public static (string? Vendor, string? Model, string? Os, string Type) FromSysDescr(string? sysDescr)
    {
        if (string.IsNullOrWhiteSpace(sysDescr)) return (null, null, null, "Network");
        var d = sysDescr.ToLowerInvariant();
        var os = sysDescr.Length > 150 ? sysDescr[..150] : sysDescr;
        if (d.Contains("cisco")) return ("Cisco", null, os, "Network");
        if (d.Contains("juniper") || d.Contains("junos")) return ("Juniper", null, os, "Network");
        if (d.Contains("fortigate") || d.Contains("fortios")) return ("Fortinet", null, os, "Network");
        if (d.Contains("procurve") || d.Contains("aruba")) return ("HPE Aruba", null, os, "Network");
        if (d.Contains("mikrotik") || d.Contains("routeros")) return ("MikroTik", null, os, "Network");
        if (d.Contains("synology") || d.Contains("diskstation")) return ("Synology", null, os, "Storage");
        if (d.Contains("qnap")) return ("QNAP", null, os, "Storage");
        if (d.Contains("printer") || d.Contains("laserjet") || d.Contains("imprimante")) return (null, null, os, "Other");
        if (d.Contains("windows")) return ("Microsoft", null, os, "Server");
        if (d.Contains("linux")) return (null, null, os, "Server");
        return (null, null, os, "Network");
    }
}
