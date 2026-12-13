using System.Reflection;

namespace SAloha.Agent;

/// <summary>
/// Inventory report sent to <c>POST /api/agent/report</c> (CFG-60): the workstation and nothing
/// else. No user data (no signed-in account, no files, no browsing, CFG-63).
/// </summary>
public sealed record Report(
    string Hostname, string? Fqdn, string? Domain, string? OperatingSystem, string? OsVersion, string? Kind,
    string? Manufacturer, string? Model, string? SerialNumber,
    IReadOnlyList<NetworkInterfaceInfo> Interfaces, IReadOnlyList<SoftwareInfo> Software, IReadOnlyList<string> Services,
    string AgentVersion);

public sealed record NetworkInterfaceInfo(string? Name, string? Mac, IReadOnlyList<string> Addresses);

public sealed record SoftwareInfo(string Name, string? Version);

/// <summary>Enrolment request (CFG-59): the token is used only once.</summary>
public sealed record EnrollRequest(string Token, string Hostname, string? OperatingSystem, string AgentVersion);

public static class AgentInfo
{
    /// <summary>Agent version (without the commit), compared with the API's (CFG-62).</summary>
    public static readonly string Version =
        (typeof(AgentInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];

    /// <summary>Report limits, aligned with the API's (5,000 software items, 300 services, 64 interfaces).</summary>
    public const int MaxSoftware = 5000, MaxServices = 300, MaxInterfaces = 64;
}
