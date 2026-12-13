using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SAloha.Api.Core.Auth;

/// <summary>
/// Sign-in through the directory; the session token is set in an HttpOnly cookie (S5, ADR-0018),
/// never exposed to the page's scripts.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController(IAuthenticator directory, TokenService tokens, Data.AppDbContext db, ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { message = "Username and password required." });

        (string Username, string DisplayName, string Role, IReadOnlyCollection<string> Groups)? result;
        try { result = await directory.AuthenticateAsync(req.Username.Trim(), req.Password); }
        catch (DirectoryUnavailableException ex)
        {
            // R6: an unreachable directory is not a credentials error.
            logger.LogError(ex, "Sign-in impossible: directory unreachable");
            return StatusCode(503, new { message = "Directory unreachable: signing in is impossible for now. Try again in a few minutes." });
        }
        if (result is null)
            return Unauthorized(new { message = "Invalid credentials, or account outside the authorised groups." });

        var (account, display, role, groups) = result.Value;
        // ADM-12: only the sign-in date is kept.
        await Administration.LastLogin.RecordAsync(db, account);
        // SOC-22: an account that receives emails has its role and groups recorded.
        await Notifications.MailPreference.RefreshAsync(db, account, display, role, groups);
        var token = tokens.Create(account, display, role, groups);
        Response.Cookies.Append(SessionCookie.Name, token, SessionCookie.Options(Request, DateTimeOffset.UtcNow.Add(tokens.Lifetime)));
        // An API client (script) that asks for it also receives the token, for the Authorization header.
        return new LoginResponse(req.ReturnToken ? token : null, account, display, role);
    }

    /// <summary>User of the current session: the interface reloads without storing anything secret.</summary>
    [HttpGet("me")]
    [Authorize(Policy = "User")]
    public ActionResult<SessionUser> Me() => new SessionUser(User.Identity?.Name ?? "",
        User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "",
        User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "User");

    /// <summary>Sign-out: the session cookie is cleared.</summary>
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options(Request, null));
        return NoContent();
    }
}
