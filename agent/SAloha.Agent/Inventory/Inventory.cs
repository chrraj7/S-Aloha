using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SAloha.Agent.Inventory;

/// <summary>
/// Inventaire du poste (CFG-63, ADR-0026 point 2) : celui que lisent déjà les collecteurs SSH et
/// WinRM de l'API — nom, système, constructeur, modèle, numéro de série, interfaces, logiciels
/// installés, services actifs. Rien de ce qui touche un utilisateur : ni compte connecté, ni
/// profil, ni fichiers, ni navigation.
/// </summary>
public static class PostInventory
{
    public static Report Collect() =>
        OperatingSystem.IsWindows() ? WindowsInventory.Collect()
        : OperatingSystem.IsLinux() ? LinuxInventory.Collect()
        : throw new PlatformNotSupportedException("Agent prévu pour Windows x64 et Linux x64.");

    /// <summary>Nom court, nom complet et domaine du poste ; un nom DNS introuvable n'empêche rien.</summary>
    public static (string Hostname, string? Fqdn, string? Domain) Names(string? domainHint = null)
    {
        var host = Dns.GetHostName().Trim().TrimEnd('.');
        string? fqdn = null;
        try
        {
            using var lookup = Task.Run(() => Dns.GetHostEntry(host).HostName);
            if (lookup.Wait(TimeSpan.FromSeconds(3)) && lookup.Result.Contains('.')) fqdn = lookup.Result.TrimEnd('.');
        }
        catch (AggregateException) { }
        var domain = Clean(domainHint) ?? Clean(IPGlobalProperties.GetIPGlobalProperties().DomainName);
        if (domain is "(none)" or "localdomain") domain = null;
        if (host.Contains('.'))
        {
            fqdn ??= host;
            domain ??= host[(host.IndexOf('.') + 1)..];
            host = host[..host.IndexOf('.')];
        }
        fqdn ??= domain is null ? null : $"{host}.{domain}";
        domain ??= fqdn?.Contains('.') == true ? fqdn[(fqdn.IndexOf('.') + 1)..] : null;
        return (host.ToLowerInvariant(), fqdn?.ToLowerInvariant(), domain?.ToLowerInvariant());
    }

    /// <summary>Interfaces réseau actives, hors boucle locale : nom, MAC, adresses.</summary>
    public static List<NetworkInterfaceInfo> Interfaces() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                        && n.OperationalStatus == OperationalStatus.Up)
            .Select(n => new NetworkInterfaceInfo(Clean(n.Name), Mac(n.GetPhysicalAddress()),
                n.GetIPProperties().UnicastAddresses.Select(a => a.Address)
                    .Where(a => a.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6 && !IPAddress.IsLoopback(a))
                    // Sans la zone d'une adresse de lien local (« fe80::1%2 ») : l'API attend une adresse seule.
                    .Select(a => a.ToString().Split('%')[0]).Take(16).ToList()))
            .Where(i => i.Mac is not null || i.Addresses.Count > 0)
            .Take(AgentInfo.MaxInterfaces).ToList();

    /// <summary>MAC au format 00:1A:2B:3C:4D:5E ; vide ou nulle, rien.</summary>
    public static string? Mac(PhysicalAddress address)
    {
        var bytes = address.GetAddressBytes();
        return bytes.Length == 6 && bytes.Any(b => b != 0) ? string.Join(':', bytes.Select(b => b.ToString("X2"))) : null;
    }

    private static readonly string[] Placeholders =
        ["", "0", "none", "default string", "to be filled by o.e.m.", "not specified", "not applicable", "system serial number",
         "system product name", "system manufacturer", "o.e.m.", "123456789"];

    /// <summary>Valeur utile d'un champ du micrologiciel : les valeurs de remplissage des constructeurs sont écartées.</summary>
    public static string? Useful(string? value) => Clean(value) is { } v && !Placeholders.Contains(v.ToLowerInvariant()) ? v : null;

    public static string? Clean(string? value, int max = 200)
    {
        value = value?.Replace('\0', ' ').Trim();
        return string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..max];
    }

    /// <summary>Logiciels sans doublon, dans la limite de l'API.</summary>
    public static List<SoftwareInfo> Distinct(IEnumerable<SoftwareInfo> software) =>
        software.DistinctBy(s => (s.Name.ToLowerInvariant(), s.Version)).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .Take(AgentInfo.MaxSoftware).ToList();

    /// <summary>Services sans doublon, triés, dans la limite de l'API.</summary>
    public static List<string> Distinct(IEnumerable<string> services) =>
        services.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).Take(AgentInfo.MaxServices).ToList();

    /// <summary>
    /// Type SMBIOS du châssis (DMI) → « workstation » (bureau, portable, tablette…) ou « server »
    /// (serveur, lame, baie) ; sinon rien.
    /// </summary>
    public static string? KindOfChassis(int? chassis) => chassis switch
    {
        3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 13 or 14 or 15 or 16 or 30 or 31 or 32 or 35 or 36 => "workstation",
        17 or 23 or 25 or 28 or 29 => "server",
        _ => null,
    };
}
