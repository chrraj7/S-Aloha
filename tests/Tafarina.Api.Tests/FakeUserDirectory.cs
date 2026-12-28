using Tafarina.Api.Core.Auth;

namespace Tafarina.Api.Tests;

/// <summary>
/// Annuaire de test (INC-13), sans LDAP : le rôle se lit dans l'identifiant — « admin » →
/// Admin, « manager » ou « chef » → Manager, « inconnu » → absent de l'annuaire,
/// « annuaire.hs » → annuaire injoignable, sinon User. Les groupes suivent « @groupe ». Comptes
/// des autres tests : hery.rakoto Admin, lova.rabe Manager.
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
/// RED-08 : comptes de l'annuaire de test, sans LDAP — <c>lova.rabe</c>, <c>hery.rakoto</c>, <c>fara.rasoa</c> (casse
/// ignorée) ; un nom qui contient « annuaire.hs » rend l'annuaire injoignable.
/// </summary>
public sealed class FakeAccountDirectory : IAccountDirectory
{
    private static readonly HashSet<string> Known = new(["lova.rabe", "hery.rakoto", "fara.rasoa"], StringComparer.OrdinalIgnoreCase);

    public Task<IReadOnlyList<string>> ExistingAsync(IReadOnlyCollection<string> names) =>
        names.Any(n => n.Contains("annuaire.hs", StringComparison.OrdinalIgnoreCase))
            ? throw new DirectoryUnavailableException("Annuaire injoignable (test)")
            : Task.FromResult<IReadOnlyList<string>>(names.Where(Known.Contains).ToList());
}
