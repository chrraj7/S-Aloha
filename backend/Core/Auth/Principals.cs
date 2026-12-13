using System.Security.Claims;

namespace SAloha.Api.Core.Auth;

/// <summary>
/// Identity of the signed-in user as the assignment rules see it: their account and AD groups,
/// carried by the token (SOC-10). The AD ignores case: the keys are in lower case (M2).
/// </summary>
public static class Principals
{
    /// <summary>
    /// Claim type of an AD group (short name, CN), one claim per group. Neither "group" nor
    /// "groups": the JWT handler would rename these types when reading the token.
    /// </summary>
    public const string GroupClaim = "adgroup";

    public static string MeKey(this ClaimsPrincipal user) => (user.Identity?.Name ?? "").ToLowerInvariant();

    /// <summary>AD groups of the user, in lower case; empty for a token issued before SOC-10.</summary>
    public static List<string> GroupKeys(this ClaimsPrincipal user) =>
        user.FindAll(GroupClaim).Select(c => c.Value.ToLowerInvariant()).Distinct().ToList();

    /// <summary>True if (type, id) names the user or one of their groups.</summary>
    public static bool Designates(this ClaimsPrincipal user, string? type, string? id) => Designates(user.MeKey(), user.GroupKeys(), type, id);

    /// <summary>
    /// Same rule for an account outside the current request (assisted drafting, RED-03: the sources are read with the
    /// requester's rights, kept with the request): keys in lower case.
    /// </summary>
    public static bool Designates(string me, IReadOnlyCollection<string> groups, string? type, string? id) =>
        id is not null && (type == "Group" ? groups.Contains(id.ToLowerInvariant()) : id.ToLowerInvariant() == me);
}
