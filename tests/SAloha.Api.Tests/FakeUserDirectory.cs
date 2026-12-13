using SAloha.Api.Core.Auth;

namespace SAloha.Api.Tests;

/// <summary>
/// Test directory (INC-13), without LDAP: the role is read from the identifier — "admin" →
/// Admin, "manager" or "chef" → Manager, "inconnu" → absent from the directory,
/// "annuaire.hs" → directory unreachable, otherwise User. The groups follow "@groupe". Accounts
/// of the other tests: hery.rakoto Admin, lova.rabe Manager.
/// </summary>
public sealed class FakeUserDirectory : IUserDirectory
{
    public Task<DirectoryAccount?> FindAsync(string username) => Task.FromResult(Find(username));

    public static DirectoryAccount? Find(string username)
    {
        var name = username.ToLowerInvariant();
        if (name.Contains("annuaire.hs")) throw new InvalidOperationException("Annuaire injoignable (test)");
        if (name.Contains("inconnu")) return null;
        var parts = name.Split('@');
        var role = parts[0] == "hery.rakoto" || parts[0].Contains("admin") ? "Admin"
            : parts[0] == "lova.rabe" ? "Manager"
            : parts[0].Contains("admin") ? "Admin" : parts[0].Contains("manager") || parts[0].Contains("chef") ? "Manager" : "User";
        return new DirectoryAccount(role, parts.Skip(1).ToList());
    }
}

/// <summary>
/// RED-08: accounts of the test directory, without LDAP — <c>lova.rabe</c>, <c>hery.rakoto</c>, <c>fara.rasoa</c> (case
/// ignored); a name that contains "annuaire.hs" makes the directory unreachable.
/// </summary>
public sealed class FakeAccountDirectory : IAccountDirectory
{
    private static readonly HashSet<string> Known = new(["lova.rabe", "hery.rakoto", "fara.rasoa"], StringComparer.OrdinalIgnoreCase);

    public Task<IReadOnlyList<string>> ExistingAsync(IReadOnlyCollection<string> names) =>
        names.Any(n => n.Contains("annuaire.hs", StringComparison.OrdinalIgnoreCase))
            ? throw new DirectoryUnavailableException("Annuaire injoignable (test)")
            : Task.FromResult<IReadOnlyList<string>>(names.Where(Known.Contains).ToList());
}
