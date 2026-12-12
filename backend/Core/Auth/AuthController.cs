using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SAloha.Api.Core.Auth;

/// <summary>
/// Connexion par l'annuaire ; le jeton de session est posé dans un cookie HttpOnly (S5,
/// ADR-0018), jamais exposé aux scripts de la page.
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
            // R6 : un annuaire injoignable n'est pas une erreur d'identifiants.
            logger.LogError(ex, "Sign-in impossible: directory unreachable");
            return StatusCode(503, new { message = "Directory unreachable: signing in is impossible for now. Try again in a few minutes." });
        }
        if (result is null)
            return Unauthorized(new { message = "Invalid credentials, or account outside the authorised groups." });

        var (account, display, role, groups) = result.Value;
        // ADM-12 : seule la date de connexion est retenue.
        await Administration.LastLogin.RecordAsync(db, account);
        // SOC-22 : un compte qui reçoit des courriels voit son rôle et ses groupes relevés.
        await Notifications.MailPreference.RefreshAsync(db, account, display, role, groups);
        var token = tokens.Create(account, display, role, groups);
        Response.Cookies.Append(SessionCookie.Name, token, SessionCookie.Options(Request, DateTimeOffset.UtcNow.Add(tokens.Lifetime)));
        // Un client d'API (script) qui le demande reçoit aussi le jeton, pour l'en-tête Authorization.
        return new LoginResponse(req.ReturnToken ? token : null, account, display, role);
    }

    /// <summary>Utilisateur de la session en cours : l'interface se recharge sans rien stocker de secret.</summary>
    [HttpGet("me")]
    [Authorize(Policy = "User")]
    public ActionResult<SessionUser> Me() => new SessionUser(User.Identity?.Name ?? "",
        User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "",
        User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "User");

    /// <summary>Déconnexion : le cookie de session est effacé.</summary>
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options(Request, null));
        return NoContent();
    }
}
