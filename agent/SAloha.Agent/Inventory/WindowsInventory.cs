using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.ServiceProcess;
using Microsoft.Win32;

namespace SAloha.Agent.Inventory;

/// <summary>
/// Inventory on Windows: system and type (registry), manufacturer, model, serial number and
/// chassis (SMBIOS table), software installed for the machine ("Uninstall" keys of HKLM, in
/// 64 and 32 bits — never those of a user profile), started services.
/// </summary>
[SupportedOSPlatform("windows")]
public static class WindowsInventory
{
    private const string Uninstall = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    public static Report Collect()
    {
        var (host, fqdn, domain) = PostInventory.Names(IPGlobalProperties.GetIPGlobalProperties().DomainName);
        using var current = Machine().OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var (os, version) = WindowsFacts.OsName(current?.GetValue("ProductName") as string, current?.GetValue("CurrentBuild") as string,
            current?.GetValue("DisplayVersion") as string ?? current?.GetValue("ReleaseId") as string);
        using var options = Machine().OpenSubKey(@"SYSTEM\CurrentControlSet\Control\ProductOptions");
        var smbios = Smbios.Parse(FirmwareTable());
        var kind = WindowsFacts.KindOfProduct(options?.GetValue("ProductType") as string) ?? PostInventory.KindOfChassis(smbios.Chassis);
        return new Report(host, fqdn, domain, os, version, kind,
            smbios.Manufacturer, smbios.Product, smbios.Serial,
            PostInventory.Interfaces(), PostInventory.Distinct(Software()), PostInventory.Distinct(Services()),
            AgentInfo.Version);
    }

    private static RegistryKey Machine(RegistryView view = RegistryView.Registry64) => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);

    private static IEnumerable<SoftwareInfo> Software()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            using var root = Machine(view).OpenSubKey(Uninstall);
            if (root is null) continue;
            foreach (var name in root.GetSubKeyNames())
            {
                using var key = root.OpenSubKey(name);
                if (key is null) continue;
                // System components and updates of a product: not separately installed software.
                if (key.GetValue("SystemComponent") is int and 1 || key.GetValue("ParentKeyName") is not null) continue;
                if (PostInventory.Clean(key.GetValue("DisplayName") as string) is { } display)
                    yield return new SoftwareInfo(display, PostInventory.Clean(key.GetValue("DisplayVersion") as string, 100));
            }
        }
    }

    private static IEnumerable<string> Services()
    {
        foreach (var service in ServiceController.GetServices())
            using (service)
                if (service.Status == ServiceControllerStatus.Running) yield return service.ServiceName;
    }

    /// <summary>Raw SMBIOS table; empty if the firmware gives none.</summary>
    private static byte[] FirmwareTable()
    {
        const uint Rsmb = 0x52534D42; // 'RSMB'
        var size = GetSystemFirmwareTable(Rsmb, 0, null, 0);
        if (size == 0) return [];
        var buffer = new byte[size];
        return GetSystemFirmwareTable(Rsmb, 0, buffer, size) == size ? buffer : [];
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetSystemFirmwareTable(uint provider, uint tableId, [Out] byte[]? buffer, uint size);
}

/// <summary>Windows mappings without a system call (testable anywhere).</summary>
public static class WindowsFacts
{
    /// <summary>
    /// System name: <c>ProductName</c> from the registry, which still says "Windows 10" on a
    /// Windows 11 (build 22000 and later); version: <c>DisplayVersion</c> (24H2…).
    /// </summary>
    public static (string? Os, string? Version) OsName(string? productName, string? build, string? displayVersion)
    {
        var name = PostInventory.Clean(productName, 150);
        if (name is not null && name.StartsWith("Windows 10", StringComparison.Ordinal)
            && int.TryParse(build, out var b) && b >= 22000)
            name = "Windows 11" + name["Windows 10".Length..];
        return (name, PostInventory.Clean(displayVersion, 30));
    }

    /// <summary><c>ProductType</c>: WinNT → workstation; ServerNT, LanmanNT → server.</summary>
    public static string? KindOfProduct(string? productType) => productType?.Trim().ToLowerInvariant() switch
    {
        "winnt" => "workstation",
        "servernt" or "lanmannt" => "server",
        _ => null,
    };
}
