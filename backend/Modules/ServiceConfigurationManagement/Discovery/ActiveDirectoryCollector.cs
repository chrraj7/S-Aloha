using Novell.Directory.Ldap;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

/// <summary>
/// Active computer accounts of the directory (LDAP / LDAPS): DNS name, system and version.
/// Paged search (an AD limits a page to 1,000 results). Bind with the domain account chosen
/// in the vault, otherwise with the API's service account; base of the search: the task's
/// target, otherwise <c>Ldap:BaseDn</c>.
/// </summary>
public class ActiveDirectoryCollector(IConfiguration config) : IDiscoveryCollector
{
    public string ScanType => "ActiveDirectory";
    // Computer accounts not disabled (bit 2 of userAccountControl).
    private const string Filter = "(&(objectCategory=computer)(!(userAccountControl:1.2.840.113556.1.4.803:=2)))";
    private static readonly string[] Attributes = ["name", "dNSHostName", "operatingSystem", "operatingSystemVersion", "distinguishedName"];

    public async Task<List<Observation>> CollectAsync(CollectContext context, CancellationToken ct)
    {
        var timeoutMs = (int.TryParse(config["Ldap:TimeoutSeconds"], out var s) && s > 0 ? s : 5) * 1000;
        using var conn = new LdapConnection { SecureSocketLayer = bool.Parse(config["Ldap:UseSsl"] ?? "false"), ConnectionTimeout = timeoutMs };
        Core.Auth.LdapTls.Apply(conn, config);   // LDAPS: the directory's authority (S2)
        var constraints = conn.Constraints;
        constraints.TimeLimit = timeoutMs * 6;
        conn.Constraints = constraints;
        await conn.ConnectAsync(config["Ldap:Host"]!, int.Parse(config["Ldap:Port"] ?? "389"));
        var (dn, password) = context.Credential is { } c
            ? (BindName(c), context.Secret ?? "")
            : (config["Ldap:BindUser"]!, config["Ldap:BindPassword"]!);
        await conn.BindAsync(dn, password);

        var baseDn = string.IsNullOrWhiteSpace(context.Job.TargetRange) ? config["Ldap:BaseDn"]! : context.Job.TargetRange.Trim();
        // Referrals of an AD (Configuration, DNS zones) skipped: see LdapService.SearchEntriesAsync.
        var entries = await Core.Auth.LdapService.SearchEntriesAsync(conn, baseDn, Filter, Attributes, 1000, ct);
        return entries.Select(e =>
        {
            var os = Attr(e, "operatingSystem");
            var version = Attr(e, "operatingSystemVersion");
            var server = os?.Contains("Server", StringComparison.OrdinalIgnoreCase) == true;
            return new Observation("ActiveDirectory",
                Hostname: (Attr(e, "dNSHostName") ?? Attr(e, "name"))?.ToLowerInvariant(),
                Os: os is null ? null : version is null ? os : $"{os} ({version})",
                Type: server ? "Server" : "Workstation", InDirectory: true, Raw: e.Dn);
        }).Where(o => o.Hostname is not null).ToList();
    }

    /// <summary>Bind name of a domain account: UPN or DOMAIN\account as they are, otherwise prefixed with the domain.</summary>
    private static string BindName(DiscoveryCredential c)
    {
        var user = c.Username ?? "";
        return user.Contains('@') || user.Contains('\\') || string.IsNullOrWhiteSpace(c.Domain) ? user : $"{c.Domain}\\{user}";
    }

    private static string? Attr(LdapEntry e, string name)
    {
        try { return e.GetOrDefault(name, null!)?.StringValue is { Length: > 0 } v ? v : null; }
        catch (KeyNotFoundException) { return null; }
    }
}
