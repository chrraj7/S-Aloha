using Novell.Directory.Ldap;
using SAloha.Api.Core.Directory;

namespace SAloha.Api.Core.Auth;

public class LdapService(IConfiguration config, ILogger<LdapService> logger) : IUserDirectory, IAuthenticator, IDirectoryRoster, IAccountDirectory
{
    private string Host => config["Ldap:Host"]!;
    private int Port => int.Parse(config["Ldap:Port"] ?? "389");
    private bool UseSsl => bool.Parse(config["Ldap:UseSsl"] ?? "false");
    private string BaseDn => config["Ldap:BaseDn"]!;
    /// <summary>R7: maximum time for connecting and for each operation (5 s by default).</summary>
    private int TimeoutMs => (int.TryParse(config["Ldap:TimeoutSeconds"], out var s) && s > 0 ? s : 5) * 1000;

    // Novell.Directory.Ldap 4: asynchronous API (connection, bind, search).
    // R6: server absent or unreachable, or service account refused → DirectoryUnavailableException;
    // only the bind of a user with a wrong password stays an LdapException.
    private async Task<LdapConnection> ConnectAsync(string dn, string password, bool service = false)
    {
        var conn = new LdapConnection { SecureSocketLayer = UseSsl, ConnectionTimeout = TimeoutMs };
        // LDAPS with the directory's authority (S2); without a setting, the system's default validation.
        try { LdapTls.Apply(conn, config); }
        catch (InvalidOperationException ex)
        {
            conn.Dispose();
            logger.LogError("{Message}", ex.Message);
            throw new DirectoryUnavailableException(ex.Message, ex);
        }
        var constraints = conn.Constraints;
        constraints.TimeLimit = TimeoutMs;   // bind and searches bounded (R7)
        conn.Constraints = constraints;
        try
        {
            await conn.ConnectAsync(Host, Port);
        }
        catch (Exception ex)
        {
            conn.Dispose();
            throw new DirectoryUnavailableException($"Directory unreachable ({Host}:{Port}).", ex);
        }
        try
        {
            await conn.BindAsync(dn, password);
            return conn;
        }
        catch (LdapException ex) when (service || Unavailable(ex))
        {
            conn.Dispose();
            throw new DirectoryUnavailableException(service ? "Directory service account refused." : "Directory unreachable.", ex);
        }
        catch
        {
            conn.Dispose();
            throw;
        }
    }

    /// <summary>LDAP codes of an unreachable or unavailable server (and not of a refusal).</summary>
    private static bool Unavailable(LdapException ex) => ex.ResultCode is LdapException.ServerDown or LdapException.ConnectError
        or LdapException.Unavailable or LdapException.Busy or LdapException.LdapTimeout;

    private Task<LdapConnection> ServiceConnectAsync() =>
        ConnectAsync(config["Ldap:BindUser"]!, config["Ldap:BindPassword"]!, service: true);

    /// <summary>ADM-20: the directory answers and accepts the service account; raises <see cref="DirectoryUnavailableException"/> otherwise.</summary>
    public async Task ProbeAsync()
    {
        using var _ = await ServiceConnectAsync();
    }

    /// <summary>
    /// Entries of a subtree search, <paramref name="max"/> at most. The referrals an AD returns from
    /// the root of the domain (Configuration, DomainDnsZones, ForestDnsZones) are skipped: Novell's
    /// paged search raises them as exceptions and following them would require resolving the domain
    /// name. The server's size limit (MaxPageSize, 1,000 by default on an AD) stops reading without
    /// losing the entries read.
    /// </summary>
    public static async Task<List<LdapEntry>> SearchEntriesAsync(LdapConnection conn, string baseDn, string filter, string[] attributes,
        int max, CancellationToken ct = default)
    {
        var constraints = new LdapSearchConstraints(conn.SearchConstraints) { MaxResults = max, ReferralFollowing = false };
        var search = await conn.SearchAsync(baseDn, LdapConnection.ScopeSub, filter, attributes, false, constraints, ct);
        var entries = new List<LdapEntry>();
        try
        {
            while (entries.Count < max && await search.HasMoreAsync(ct))
            {
                try { entries.Add(await search.NextAsync(ct)); }
                catch (LdapReferralException) { /* référence vers une autre partition */ }
            }
        }
        catch (LdapException ex) when (ex.ResultCode == LdapException.SizeLimitExceeded) { /* limite du serveur : entrées lues gardées */ }
        return entries;
    }

    /// <summary>First entry of a search; the referrals of an AD (Configuration, DomainDnsZones…) are not accounts.</summary>
    private static async Task<LdapEntry?> FirstEntryAsync(ILdapSearchResults search)
    {
        while (await search.HasMoreAsync())
        {
            try { return await search.NextAsync(); }
            catch (LdapReferralException) { }
        }
        return null;
    }

    /// <summary>
    /// Authenticates the user and returns (sAMAccountName from the directory, displayName,
    /// application role) or null. The identifier returned is the AD's, not the input: the AD
    /// ignores case, the application compares strings (M2, review of 2026-10-06). The user's
    /// direct AD groups (CN) are returned for the token (SOC-10).
    /// </summary>
    public async Task<(string Username, string DisplayName, string Role, IReadOnlyCollection<string> Groups)?> AuthenticateAsync(string username, string password)
    {
        // O2: duration and result of the sign-in (without identifier or password in the trace).
        using var activity = Core.Observability.Telemetry.Source.StartActivity("Directory: sign-in");
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var outcome = "unreachable";
        try
        {
            var result = await AuthenticateCoreAsync(username, password);
            outcome = result is null ? "refusal" : "ok";
            return result;
        }
        finally
        {
            activity?.SetTag("saloha.result", outcome);
            Core.Observability.Telemetry.DirectoryLogin.Record(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds,
                new KeyValuePair<string, object?>("result", outcome));
        }
    }

    private async Task<(string Username, string DisplayName, string Role, IReadOnlyCollection<string> Groups)?> AuthenticateCoreAsync(string username, string password)
    {
        try
        {
            using var svc = await ServiceConnectAsync();
            var filter = string.Format(config["Ldap:UserFilter"] ?? "(sAMAccountName={0})", EscapeFilter(username));
            var search = await svc.SearchAsync(BaseDn, LdapConnection.ScopeSub, filter,
                new[] { "distinguishedName", "sAMAccountName", "displayName", "memberOf" }, false);
            var entry = await FirstEntryAsync(search);
            if (entry is null) return null;

            // checks the password through a bind with the user's DN
            using (var userConn = await ConnectAsync(entry.Dn, password)) { }

            var display = GetAttr(entry, "displayName") ?? username;
            var groups = GetAttrValues(entry, "memberOf")
                .Select(dn => dn.Split(',')[0].Replace("CN=", "", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var account = GetAttr(entry, "sAMAccountName") ?? username;
            var role = ResolveRole(groups);
            return role is null ? null : (account, display, role, groups);
        }
        catch (LdapException ex) when (Unavailable(ex))
        {
            throw new DirectoryUnavailableException("Directory unreachable.", ex);
        }
        catch (LdapException ex)
        {
            // Unauthenticated input: without removing line breaks, a forged identifier would
            // inject fake lines into the log.
            var logged = username.Replace("\r", "").Replace("\n", "");
            logger.LogWarning(ex, "LDAP authentication failed for {User}", logged);
            return null;
        }
    }

    /// <summary>INC-13: role and groups of an account, read through the service account (without the user's password).</summary>
    public async Task<DirectoryAccount?> FindAsync(string username)
    {
        using var svc = await ServiceConnectAsync();
        var filter = string.Format(config["Ldap:UserFilter"] ?? "(sAMAccountName={0})", EscapeFilter(username));
        var search = await svc.SearchAsync(BaseDn, LdapConnection.ScopeSub, filter, new[] { "memberOf" }, false);
        // An AD returns referrals (DomainDnsZones…): they are ignored. Without this, a nonexistent
        // account raised an exception, taken for an unreachable directory.
        var entry = await FirstEntryAsync(search);
        if (entry is null) return null;
        var groups = GetAttrValues(entry, "memberOf")
            .Select(dn => dn.Split(',')[0].Replace("CN=", "", StringComparison.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var role = ResolveRole(groups);
        return role is null ? null : new DirectoryAccount(role, groups);
    }

    /// <summary>
    /// RED-08: the names that are directory accounts (<c>Ldap:UserFilter</c> filter), on a single bind of the service
    /// account, one search bounded per name; the caller limits their number.
    /// </summary>
    public async Task<IReadOnlyList<string>> ExistingAsync(IReadOnlyCollection<string> names)
    {
        try
        {
            using var svc = await ServiceConnectAsync();
            var found = new List<string>();
            foreach (var name in names)
            {
                var filter = string.Format(config["Ldap:UserFilter"] ?? "(sAMAccountName={0})", EscapeFilter(name));
                if ((await SearchEntriesAsync(svc, BaseDn, filter, ["cn"], 1)).Count > 0) found.Add(name);
            }
            return found;
        }
        catch (LdapException ex) when (Unavailable(ex))
        {
            throw new DirectoryUnavailableException("Directory unreachable.", ex);
        }
    }

    private string? ResolveRole(HashSet<string> groups)
    {
        var map = config.GetSection("Ldap:Groups").GetChildren(); // Admin, Manager, User -> AD group name
        foreach (var role in new[] { "Admin", "Manager", "User" })
        {
            var g = config[$"Ldap:Groups:{role}"];
            if (g != null && groups.Contains(g)) return role;
        }
        return null; // user outside the allowed groups
    }

    /// <summary>
    /// ADM-10: direct members of the role groups (`Ldap:Groups`), through a paged search on
    /// `memberOf`; an account that is a member of several groups only appears once, with its
    /// highest role.
    /// </summary>
    public async Task<List<RosterEntry>> RoleMembersAsync()
    {
        try
        {
            using var svc = await ServiceConnectAsync();
            var members = new Dictionary<string, (string Display, HashSet<string> Groups)>(StringComparer.OrdinalIgnoreCase);
            foreach (var role in new[] { "Admin", "Manager", "User" })
            {
                var name = config[$"Ldap:Groups:{role}"];
                if (string.IsNullOrWhiteSpace(name)) continue;
                var groups = await SearchEntriesAsync(svc, BaseDn, $"(&(objectClass=group)(cn={EscapeFilter(name)}))", ["distinguishedName"], 1);
                if (groups.FirstOrDefault() is not { } group) continue;
                var users = await SearchEntriesAsync(svc, BaseDn, $"(&(objectClass=user)(memberOf={EscapeFilter(group.Dn)}))",
                    ["sAMAccountName", "displayName", "memberOf"], 1000);
                foreach (var u in users)
                {
                    var account = GetAttr(u, "sAMAccountName");
                    if (account is null || members.ContainsKey(account)) continue;
                    members[account] = (GetAttr(u, "displayName") ?? account, GetAttrValues(u, "memberOf")
                        .Select(dn => dn.Split(',')[0].Replace("CN=", "", StringComparison.OrdinalIgnoreCase))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase));
                }
            }
            var roleGroups = new[] { "Admin", "Manager", "User" }.Select(r => config[$"Ldap:Groups:{r}"]).OfType<string>().ToList();
            return members.Select(m => new RosterEntry(m.Key, m.Value.Display, ResolveRole(m.Value.Groups) ?? "User",
                    roleGroups.Where(g => m.Value.Groups.Contains(g)).ToList(), m.Value.Groups.Order().ToList()))
                .OrderBy(e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        catch (LdapException ex) when (Unavailable(ex))
        {
            throw new DirectoryUnavailableException("Directory unreachable.", ex);
        }
    }

    /// <summary>Search for users and groups for RACI assignment.</summary>
    public async Task<List<DirectoryEntry>> SearchAsync(string query, int max = 15)
    {
        var results = new List<DirectoryEntry>();
        using var svc = await ServiceConnectAsync();
        var q = EscapeFilter(query);
        var filter = $"(|(&(objectClass=user)(|(sAMAccountName=*{q}*)(displayName=*{q}*)))(&(objectClass=group)(cn=*{q}*)))";
        var search = await svc.SearchAsync(BaseDn, LdapConnection.ScopeSub, filter,
            new[] { "sAMAccountName", "displayName", "cn", "objectClass" }, false);
        while (results.Count < max && await search.HasMoreAsync())
        {
            try
            {
                var e = await search.NextAsync();
                var classes = GetAttrValues(e, "objectClass");
                bool isGroup = classes.Contains("group");
                var id = GetAttr(e, isGroup ? "cn" : "sAMAccountName") ?? "";
                var name = GetAttr(e, "displayName") ?? GetAttr(e, "cn") ?? id;
                if (id != "") results.Add(new DirectoryEntry(id, name, isGroup ? "Group" : "User"));
            }
            catch (LdapReferralException) { /* ignorer les référents */ }
        }
        return results;
    }

    private static string? GetAttr(LdapEntry e, string attr)
    {
        try { return e.GetOrDefault(attr, null!)?.StringValue; }
        catch { return null; }
    }

    private static IEnumerable<string> GetAttrValues(LdapEntry e, string attr)
    {
        try { return e.GetOrDefault(attr, null!)?.StringValueArray ?? Array.Empty<string>(); }
        catch { return Array.Empty<string>(); }
    }

    private static string EscapeFilter(string v) => v
        .Replace(@"\", @"\5c").Replace("*", @"\2a")
        .Replace("(", @"\28").Replace(")", @"\29").Replace("\0", @"\00");
}
