using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Perimeters;

/// <summary>
/// Scope of the signed-in user: their effective role on each perimeter (PER-03). Admin: global scope. Otherwise, the
/// highest of the roles their direct assignments and those of their AD groups give them (SOC-10), on the perimeters that
/// are not deleted. An account that no assignment names (neither directly nor through its groups) is deemed assigned to
/// "Organisation" with its AD role (PER-10, ADR-0014 D3): the first assignment created by the Admin does not cut off
/// the others' access.
/// </summary>
public sealed class PerimeterScope(bool global, IReadOnlyDictionary<int, string> roles)
{
    public bool Global => global;
    /// <summary>Perimeters where the user has a role (empty for the Admin: they have them all).</summary>
    public IReadOnlyCollection<int> Ids => roles.Keys.ToList();
    public IReadOnlyDictionary<int, string> Roles => roles;
    public bool Sees(int perimeterId) => global || roles.ContainsKey(perimeterId);
    public bool ManagerOn(int perimeterId) => global || roles.GetValueOrDefault(perimeterId) == "Manager";
    /// <summary>Perimeters where the user is a manager (decision blocks of the console, PER-09).</summary>
    public IReadOnlyCollection<int> ManagedIds => roles.Where(r => r.Value == "Manager").Select(r => r.Key).ToList();
    /// <summary>Visible end of a link or search result: within one's perimeters, or shared (PER-05, PER-08).</summary>
    public bool Sees(Links.LinkTarget t) => t.Shared || Sees(t.PerimeterId);
}

public class PerimeterAccess(AppDbContext db, IHttpContextAccessor http)
{
    private PerimeterScope? _scope;

    public async Task<PerimeterScope> GetAsync()
    {
        if (_scope is not null) return _scope;
        var user = http.HttpContext!.User;
        if (user.IsInRole("Admin")) return _scope = new PerimeterScope(true, new Dictionary<int, string>());

        var adRole = user.IsInRole("Manager") ? "Manager" : "User";
        return _scope = new PerimeterScope(false, await RolesAsync(db, user.MeKey(), user.GroupKeys(), adRole));
    }

    /// <summary>
    /// Role per perimeter of an account, from its direct or group assignments; without any assignment, its AD role
    /// applies on "Organisation" (PER-10).
    /// </summary>
    public static async Task<Dictionary<int, string>> RolesAsync(AppDbContext db, string me, IReadOnlyCollection<string> groups, string adRole)
    {
        var mine = await db.PerimeterAssignments.AsNoTracking()
            .Where(a => a.Perimeter!.DeletedAt == null
                        && (a.PrincipalType == "Group" ? groups.Contains(a.PrincipalId.ToLower()) : a.PrincipalId.ToLower() == me))
            .Select(a => new { a.PerimeterId, a.Role }).ToListAsync();
        // ADR-0014 D4: the role per perimeter prevails over the AD role (an AD User can be Manager of a perimeter).
        return mine.Count == 0
            ? new Dictionary<int, string> { [Perimeter.DefaultId] = adRole }
            : mine.GroupBy(a => a.PerimeterId).ToDictionary(g => g.Key, g => g.Any(a => a.Role == "Manager") ? "Manager" : "User");
    }

    /// <summary>
    /// INC-13: is another account a manager of this perimeter? Admin everywhere; otherwise role per perimeter (PER-03).
    /// Null if the account is unknown to the directory or outside the allowed groups; an unreachable directory raises an
    /// exception.
    /// </summary>
    public static async Task<bool?> IsManagerAsync(AppDbContext db, IUserDirectory directory, string username, int perimeterId)
    {
        var account = await directory.FindAsync(username);
        if (account is null) return null;
        if (account.Role == "Admin") return true;
        var groups = account.Groups.Select(g => g.ToLowerInvariant()).ToList();
        var roles = await RolesAsync(db, username.ToLowerInvariant(), groups, account.Role == "Manager" ? "Manager" : "User");
        return roles.GetValueOrDefault(perimeterId) == "Manager";
    }

    /// <summary>
    /// PER-04: perimeter of a new record — the one requested, or the user's only perimeter ("Organisation" for the
    /// Admin). Refusal: perimeter to choose (400), outside one's perimeters (403), deleted (400).
    /// </summary>
    public async Task<(int? Id, string? Error, bool Forbidden)> ChooseAsync(int? requested)
    {
        var scope = await GetAsync();
        var id = requested ?? (scope.Global ? Perimeter.DefaultId : scope.Ids.Count == 1 ? scope.Ids.First() : null);
        if (id is null)
            return scope.Ids.Count == 0 ? (null, null, true) : (null, "Choose the record's perimeter.", false);
        if (!scope.Sees(id.Value)) return (null, null, true);
        if (!await db.Perimeters.AnyAsync(p => p.Id == id && p.DeletedAt == null))
            return (null, "This perimeter does not exist or has been deleted.", false);
        return (id, null, false);
    }

    /// <summary>PER-07: moving a record requires being a manager of both perimeters (or Admin).</summary>
    public async Task<(string? Error, bool Forbidden)> CheckMoveAsync(int from, int to)
    {
        var scope = await GetAsync();
        if (!scope.ManagerOn(from) || !scope.ManagerOn(to)) return (null, true);
        return await db.Perimeters.AnyAsync(p => p.Id == to && p.DeletedAt == null)
            ? (null, false) : ("This perimeter does not exist or has been deleted.", false);
    }
}
