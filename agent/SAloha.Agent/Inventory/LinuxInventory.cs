using System.Diagnostics;
using System.Runtime.Versioning;

namespace SAloha.Agent.Inventory;

/// <summary>
/// Inventory on Linux, read as the API's SSH collector does (CFG-52): os-release,
/// DMI (<c>/sys/class/dmi/id</c>; the serial number, reserved for root, is made readable to the
/// agent's group by the installation), dpkg, rpm or apk packages, active systemd services.
/// </summary>
public static class LinuxInventory
{
    private const string Dmi = "/sys/class/dmi/id";

    [SupportedOSPlatform("linux")]
    public static Report Collect()
    {
        var (host, fqdn, domain) = PostInventory.Names();
        var os = OsName(Read("/etc/os-release"));
        var chassis = int.TryParse(Read($"{Dmi}/chassis_type")?.Trim(), out var c) ? c : (int?)null;
        return new Report(host, fqdn, domain, os, null, PostInventory.KindOfChassis(chassis) ?? "server",
            PostInventory.Useful(Read($"{Dmi}/sys_vendor")), PostInventory.Useful(Read($"{Dmi}/product_name")),
            PostInventory.Useful(Read($"{Dmi}/product_serial")),
            PostInventory.Interfaces(), PostInventory.Distinct(Packages()), PostInventory.Distinct(Services(Run("systemctl",
                "list-units", "--type=service", "--state=running", "--no-legend", "--plain"))),
            AgentInfo.Version);
    }

    private static IEnumerable<SoftwareInfo> Packages() =>
        Run("dpkg-query", "-W", "-f=${Package}\t${Version}\n") is { Length: > 0 } dpkg ? Packages(dpkg)
        : Run("rpm", "-qa", "--qf", "%{NAME}\t%{VERSION}-%{RELEASE}\n") is { Length: > 0 } rpm ? Packages(rpm)
        : Packages(Run("apk", "info", "-v"));

    /// <summary>System name: <c>PRETTY_NAME</c> from os-release, otherwise <c>NAME</c> and <c>VERSION_ID</c>.</summary>
    public static string? OsName(string? osRelease)
    {
        var values = (osRelease ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => l.Contains('=') && !l.StartsWith('#'))
            .Select(l => l.Split('=', 2)).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.First()[1].Trim('"', '\''));
        var name = values.GetValueOrDefault("PRETTY_NAME")
                   ?? string.Join(' ', new[] { values.GetValueOrDefault("NAME"), values.GetValueOrDefault("VERSION_ID") }.Where(v => v is not null));
        return PostInventory.Clean(name, 150);
    }

    /// <summary>Packages: "name⇥version" (dpkg, rpm) or "name-version-rN" (apk).</summary>
    public static IEnumerable<SoftwareInfo> Packages(string? text)
    {
        foreach (var raw in (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string name, version;
            if (raw.Contains('\t'))
            {
                var parts = raw.Split('\t', 2);
                (name, version) = (parts[0].Trim(), parts[1].Trim());
            }
            else
            {
                // apk: "musl-1.2.5-r1" → musl, 1.2.5-r1 (the version starts at the first numeric segment).
                var segments = raw.Split('-');
                var at = Array.FindIndex(segments, 1, s => s.Length > 0 && char.IsDigit(s[0]));
                if (at < 1) continue;
                (name, version) = (string.Join('-', segments[..at]), string.Join('-', segments[at..]));
            }
            if (PostInventory.Clean(name) is { } n) yield return new SoftwareInfo(n, PostInventory.Clean(version, 100));
        }
    }

    /// <summary>Running systemd services: "ssh.service loaded active running …" → "ssh".</summary>
    public static IEnumerable<string> Services(string? text) =>
        (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(l => l.Split(' ', 2)[0])
            .Where(u => u.EndsWith(".service", StringComparison.Ordinal))
            .Select(u => u[..^".service".Length]);

    private static string? Read(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path) : null; }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { return null; }
    }

    /// <summary>Runs a read command, without a shell; missing or failing, nothing.</summary>
    private static string? Run(string command, params string[] args)
    {
        try
        {
            var info = new ProcessStartInfo(command) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var a in args) info.ArgumentList.Add(a);
            using var process = Process.Start(info);
            if (process is null) return null;
            var output = process.StandardOutput.ReadToEndAsync();
            _ = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(TimeSpan.FromSeconds(30))) { process.Kill(true); return null; }
            return process.ExitCode == 0 ? output.Result : null;
        }
        catch (System.ComponentModel.Win32Exception) { return null; }
    }
}
