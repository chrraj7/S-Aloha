using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

/// <summary>
/// Non-intrusive IP sweep (CFG-46): ping, then a brief TCP connection on the task's sample ports,
/// name by reverse DNS, MAC address from the local ARP table when the host is on the same segment.
/// A host that does not answer the ping but opens a port is kept (ICMP filtered, or forbidden to
/// the API container). On the open SSH and HTTP ports, the banner the service announces by itself
/// is read (CFG-49): no authentication, no request beyond a <c>HEAD /</c>.
/// </summary>
public class NetworkScanner(ILogger<NetworkScanner> logger) : IDiscoveryCollector
{
    public string ScanType => "IpSweep";
    private const int PingTimeoutMs = 600, PortTimeoutMs = 400, DnsTimeoutMs = 1500, BannerTimeoutMs = 1500;
    /// <summary>Clear-text HTTP ports whose <c>Server</c> header is read (HTTPS: phase 3, with the certificate).</summary>
    public static readonly int[] HttpPorts = [80, 8000, 8008, 8080];

    public async Task<List<Observation>> CollectAsync(CollectContext context, CancellationToken ct)
    {
        var hosts = IpRange.Parse(context.Job.TargetRange, out var error) ?? throw new InvalidOperationException(error);
        var ports = IpRange.Ports(context.Job.PortList, out error) ?? throw new InvalidOperationException(error);
        var results = new List<Observation>();
        using var throttle = new SemaphoreSlim(Math.Max(1, context.MaxConcurrency));
        await Task.WhenAll(hosts.Select(async ip =>
        {
            await throttle.WaitAsync(ct);
            try
            {
                if (await ProbeAsync(ip, ports, ct) is { } seen) lock (results) results.Add(seen);
            }
            finally { throttle.Release(); }
        }));
        var arp = ReadArpTable();
        return results.Select(o => o with { MacAddress = arp.GetValueOrDefault(o.IpAddress!) }).ToList();
    }

    private async Task<Observation?> ProbeAsync(IPAddress ip, int[] ports, CancellationToken ct)
    {
        int? ttl = null;
        var alive = false;
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(ip, TimeSpan.FromMilliseconds(PingTimeoutMs), cancellationToken: ct);
            alive = reply.Status == IPStatus.Success;
            ttl = reply.Options?.Ttl;
        }
        catch (Exception ex) when (ex is PingException or PlatformNotSupportedException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "Ping unavailable for {Ip}: TCP probe only", ip);
        }

        var open = new List<int>();
        foreach (var port in ports)
        {
            ct.ThrowIfCancellationRequested();
            if (await IsOpenAsync(ip, port, ct)) open.Add(port);
        }
        if (!alive && open.Count == 0) return null;

        var (type, os) = Fingerprint.FromPorts(open, ttl);
        var banners = new List<(int Port, string Text)>();
        foreach (var port in open.Where(p => p == 22 || HttpPorts.Contains(p)))
            if (await ReadBannerAsync(ip, port, port == 22, ct) is { } text) banners.Add((port, text));
        var hint = Fingerprint.FromBanners(banners);
        return new Observation("IpSweep", IpAddress: ip.ToString(), Hostname: await ReverseDnsAsync(ip, ct),
            Vendor: hint.Vendor, Os: hint.Os ?? os, Type: hint.Type ?? type, OpenPorts: open.Count > 0 ? string.Join(",", open) : null,
            Banners: banners.Count > 0 ? string.Join("\n", banners.Select(b => $"{b.Port} {b.Text}")) : null);
    }

    /// <summary>
    /// CFG-49: SSH identification line ("SSH-2.0-…", sent by the server as soon as it connects) or
    /// <c>Server</c> header of a response to <c>HEAD /</c>; null otherwise.
    /// </summary>
    public static async Task<string?> ReadBannerAsync(IPAddress ip, int port, bool ssh, CancellationToken ct)
    {
        using var client = new TcpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(BannerTimeoutMs);
        try
        {
            await client.ConnectAsync(ip, port, timeout.Token);
            var stream = client.GetStream();
            if (!ssh)
            {
                var request = System.Text.Encoding.ASCII.GetBytes($"HEAD / HTTP/1.0\r\nHost: {ip}\r\nUser-Agent: S-Aloha-Discovery\r\n\r\n");
                await stream.WriteAsync(request, timeout.Token);
            }
            var buffer = new byte[4096];
            var length = 0;
            while (length < buffer.Length)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(length), timeout.Token);
                if (read == 0) break;
                length += read;
                if (ssh && Array.IndexOf(buffer, (byte)'\n', 0, length) >= 0) break;
                if (!ssh && System.Text.Encoding.ASCII.GetString(buffer, 0, length).Contains("\r\n\r\n")) break;
            }
            var text = System.Text.Encoding.ASCII.GetString(buffer, 0, length);
            return ssh ? Banner.Ssh(text) : Banner.HttpServer(text);
        }
        catch (Exception ex) when (ex is SocketException or IOException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            return null;   // silent or slow service: no banner
        }
    }

    private static async Task<bool> IsOpenAsync(IPAddress ip, int port, CancellationToken ct)
    {
        using var client = new TcpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(PortTimeoutMs);
        try
        {
            await client.ConnectAsync(ip, port, timeout.Token);
            return true;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            return false;
        }
    }

    private static async Task<string?> ReverseDnsAsync(IPAddress ip, CancellationToken ct)
    {
        try
        {
            var entry = await Dns.GetHostEntryAsync(ip.ToString(), ct).WaitAsync(TimeSpan.FromMilliseconds(DnsTimeoutMs), ct);
            return UsefulHostname(entry.HostName, ip);
        }
        catch (Exception ex) when (ex is SocketException or TimeoutException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Real name of a host, or null for a made-up name: the address itself, or the synthetic
    /// name that the DNS of a Kubernetes cluster gives to any address
    /// ("192-168-1-11.kubernetes.default.svc.cluster.local") — it would distort reconciliation.
    /// </summary>
    public static string? UsefulHostname(string? name, IPAddress ip)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var host = name.Trim().TrimEnd('.').ToLowerInvariant();
        var dashed = ip.ToString().Replace('.', '-');
        if (host == ip.ToString() || host.Split('.')[0] == dashed || host.EndsWith(".cluster.local")) return null;
        return host;
    }

    /// <summary>ARP table of the system (Linux): IP address → MAC address, for the hosts of the same segment.</summary>
    private static Dictionary<string, string> ReadArpTable()
    {
        const string path = "/proc/net/arp";
        var table = new Dictionary<string, string>();
        if (!File.Exists(path)) return table;
        foreach (var line in File.ReadLines(path).Skip(1))
        {
            var cols = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (cols.Length >= 4 && CiRules.NormalizeMac(cols[3]) is { } mac && mac != "00:00:00:00:00:00") table[cols[0]] = mac;
        }
        return table;
    }
}
