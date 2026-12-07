using System.Reflection;

namespace SAloha.Agent;

/// <summary>
/// Rapport d'inventaire envoyé à <c>POST /api/agent/report</c> (CFG-60) : le poste et rien
/// d'autre. Aucune donnée d'utilisateur (ni compte connecté, ni fichiers, ni navigation, CFG-63).
/// </summary>
public sealed record Report(
    string Hostname, string? Fqdn, string? Domain, string? OperatingSystem, string? OsVersion, string? Kind,
    string? Manufacturer, string? Model, string? SerialNumber,
    IReadOnlyList<NetworkInterfaceInfo> Interfaces, IReadOnlyList<SoftwareInfo> Software, IReadOnlyList<string> Services,
    string AgentVersion);

public sealed record NetworkInterfaceInfo(string? Name, string? Mac, IReadOnlyList<string> Addresses);

public sealed record SoftwareInfo(string Name, string? Version);

/// <summary>Demande d'enrôlement (CFG-59) : le jeton n'y sert qu'une fois.</summary>
public sealed record EnrollRequest(string Token, string Hostname, string? OperatingSystem, string AgentVersion);

public static class AgentInfo
{
    /// <summary>Version de l'agent (sans le commit), comparée à celle de l'API (CFG-62).</summary>
    public static readonly string Version =
        (typeof(AgentInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];

    /// <summary>Limites du rapport, alignées sur celles de l'API (5 000 logiciels, 300 services, 64 interfaces).</summary>
    public const int MaxSoftware = 5000, MaxServices = 300, MaxInterfaces = 64;
}
