using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Core.Auth;

/// <summary>
/// MCP-03: personal access token, created by the user for an MCP client. Only its SHA-256 hash
/// is kept; the token itself is shown only once, at creation.
/// </summary>
public class PersonalToken
{
    public int Id { get; set; }
    [MaxLength(200)] public string Username { get; set; } = "";
    [MaxLength(250)] public string DisplayName { get; set; } = "";
    [MaxLength(100)] public string Name { get; set; } = "";
    /// <summary>SHA-256 hash of the token, in lower-case hexadecimal (unique index).</summary>
    [MaxLength(64)] public string Hash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    [MaxLength(200)] public string? RevokedBy { get; set; }
    /// <summary>MCP-09: last use, kept to the minute.</summary>
    public DateTime? LastUsedAt { get; set; }
    /// <summary>MCP-04: role and groups read again from the directory, and when.</summary>
    [MaxLength(20)] public string? Role { get; set; }
    public string? GroupsJson { get; set; }
    public DateTime? CheckedAt { get; set; }

    public bool Active(DateTime now) => RevokedAt is null && ExpiresAt > now;
}

public record PersonalTokenDto(string? Name, int? Days);

public record PersonalTokenView(int Id, string Name, string Username, string DisplayName, DateTime CreatedAt, DateTime ExpiresAt, DateTime? LastUsedAt)
{
    public static PersonalTokenView From(PersonalToken t) => new(t.Id, t.Name, t.Username, t.DisplayName, t.CreatedAt, t.ExpiresAt, t.LastUsedAt);
}

/// <summary>The token in clear text, returned only once at its creation.</summary>
public record CreatedPersonalToken(PersonalTokenView Token, string Secret);

public static class PersonalTokens
{
    /// <summary>Prefix of personal tokens: it tells them apart from a session token when the header is read.</summary>
    public const string Prefix = "sat_";
    public const int MaxActive = 5, MinDays = 1, MaxDays = 90, DefaultDays = 30;
    /// <summary>MCP-04: the identity is read again from the directory at least every 5 minutes.</summary>
    public static readonly TimeSpan Recheck = TimeSpan.FromMinutes(5);
    /// <summary>MCP-09: the last use is written at most once a minute.</summary>
    public static readonly TimeSpan UseResolution = TimeSpan.FromMinutes(1);
    /// <summary>Claim of the token's identifier, for traceability (MCP-09).</summary>
    public const string TokenClaim = "personal_token";

    public static string NewSecret() => Prefix + Base64Url(RandomNumberGenerator.GetBytes(32));

    public static string HashOf(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>Does the header present a personal token? Used to choose the authentication scheme.</summary>
    public static bool Presented(HttpRequest request) =>
        request.Headers.Authorization.ToString().StartsWith("Bearer " + Prefix, StringComparison.Ordinal);

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>
/// MCP-03, MCP-04: authenticates a personal token. It only opens <c>GET</c> routes and only when the
/// MCP server is enabled; the identity is read again from the directory at the first request, then
/// every 5 minutes (account removed from the role groups: 401; directory unreachable: 503). The
/// role and groups are those of the moment, never those at creation. The token is never logged.
/// </summary>
public class PersonalTokenHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    AppDbContext db, IUserDirectory directory, IFeatureGate features) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "PersonalToken";
    /// <summary>Mark of the request: the directory did not answer (503, not 401, for <c>GET /api/me/tokens/current</c> too).</summary>
    public const string DirectoryDown = "personal-token-directory-down";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!PersonalTokens.Presented(Request)) return AuthenticateResult.NoResult();
        if (!await features.IsEnabledAsync(FeatureCatalog.McpServer, Context.RequestAborted))
            return AuthenticateResult.Fail("MCP server switched off: personal tokens refused.");
        if (!HttpMethods.IsGet(Request.Method) && !HttpMethods.IsHead(Request.Method))
            return AuthenticateResult.Fail("A personal token opens read access only.");

        var hash = PersonalTokens.HashOf(Request.Headers.Authorization.ToString()["Bearer ".Length..]);
        var now = DateTime.UtcNow;
        var token = await db.PersonalTokens.FirstOrDefaultAsync(t => t.Hash == hash, Context.RequestAborted);
        if (token is null || !token.Active(now)) return AuthenticateResult.Fail("Unknown, expired or revoked personal token.");

        if (token.CheckedAt is null || now - token.CheckedAt > PersonalTokens.Recheck)
        {
            DirectoryAccount? account;
            try { account = await directory.FindAsync(token.Username); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Logger.LogWarning("Directory unreachable for personal token {TokenId}: {Error}", token.Id, ex.Message.Split('\n')[0]);
                Context.Items[DirectoryDown] = true;
                return AuthenticateResult.Fail("Directory unreachable.");
            }
            if (account is null) return AuthenticateResult.Fail("Account outside the role groups, or disabled.");
            (token.Role, token.GroupsJson, token.CheckedAt) = (account.Role, JsonSerializer.Serialize(account.Groups), now);
        }
        if (token.LastUsedAt is null || now - token.LastUsedAt > PersonalTokens.UseResolution) token.LastUsedAt = now;
        await db.SaveChangesAsync(Context.RequestAborted);

        var groups = JsonSerializer.Deserialize<List<string>>(token.GroupsJson ?? "[]") ?? [];
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, token.Username),
            new Claim("displayName", token.DisplayName),
            new Claim(ClaimTypes.Role, token.Role!),
            new Claim(PersonalTokens.TokenClaim, token.Id.ToString()),
        }.Concat(groups.Select(g => new Claim(Principals.GroupClaim, g))), SchemeName);
        // MCP-09, on the API side: account and identifier of the token, never the token or the content.
        // Method and path come from the request: without a line break, they do not make up a fake log line.
        var method = Request.Method.Replace("\r", "").Replace("\n", "");
        var path = (Request.Path.Value ?? "").Replace("\r", "").Replace("\n", "");
        Logger.LogInformation("Personal token {TokenId} of {Username}: {Method} {Path}", token.Id, token.Username, method, path);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = Context.Items.ContainsKey(DirectoryDown) ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}
