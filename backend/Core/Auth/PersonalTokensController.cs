using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Core.Auth;

/// <summary>
/// MCP-03: personal access tokens, created and revoked by their holder (Preferences › Access
/// tokens), listed and revoked by the Admin. With the MCP server switched off, these routes do not exist (OPT-04).
/// </summary>
[ApiController]
[RequiresFeature(FeatureCatalog.McpServer)]
public class PersonalTokensController(AppDbContext db, ILogger<PersonalTokensController> logger) : ControllerBase
{
    private string Me => User.Identity?.Name ?? "";
    private string MyDisplay => User.FindFirst("displayName")?.Value ?? Me;

    private IQueryable<PersonalToken> Active() { var now = DateTime.UtcNow; return db.PersonalTokens.Where(t => t.RevokedAt == null && t.ExpiresAt > now); }

    [HttpGet("api/me/tokens")]
    [Authorize(Policy = "User")]
    public async Task<List<PersonalTokenView>> Mine() =>
        (await Active().Where(t => t.Username == Me).OrderByDescending(t => t.CreatedAt).ToListAsync()).Select(PersonalTokenView.From).ToList();

    /// <summary>
    /// MCP-01, MCP-09: the personal token presented, for the <c>mcp</c> container, which has neither a secret nor an
    /// internal route (MCP-02). MCP server switched off: 404, like every route of the feature, the container then answers
    /// 404 to <c>/mcp</c>; token absent, unknown, expired, revoked or account removed: 401; directory unreachable: 503.
    /// Open without authentication so that the feature switched off can be told apart from a refused token; it returns
    /// nothing other than the token presented.
    /// </summary>
    [HttpGet("api/me/tokens/current")]
    [AllowAnonymous]
    public async Task<ActionResult<PersonalTokenView>> Current()
    {
        if (User.Identity?.AuthenticationType != PersonalTokenHandler.SchemeName
            || !int.TryParse(User.FindFirst(PersonalTokens.TokenClaim)?.Value, out var id))
        {
            if (HttpContext.Items.ContainsKey(PersonalTokenHandler.DirectoryDown)) return StatusCode(StatusCodes.Status503ServiceUnavailable);
            Response.Headers.WWWAuthenticate = "Bearer";
            return Unauthorized();
        }
        var token = await db.PersonalTokens.AsNoTracking().FirstAsync(t => t.Id == id);
        return PersonalTokenView.From(token);
    }

    [HttpPost("api/me/tokens")]
    [Authorize(Policy = "User")]
    public async Task<IActionResult> Create(PersonalTokenDto dto)
    {
        var name = dto.Name?.Trim() ?? "";
        if (name.Length is 0 or > 100) return BadRequest(new { message = "Name the token (100 characters at most): the client that will use it." });
        var days = dto.Days ?? PersonalTokens.DefaultDays;
        if (days is < PersonalTokens.MinDays or > PersonalTokens.MaxDays)
            return BadRequest(new { message = $"Duration from {PersonalTokens.MinDays} to {PersonalTokens.MaxDays} days." });
        if (await Active().CountAsync(t => t.Username == Me) >= PersonalTokens.MaxActive)
            return BadRequest(new { message = $"{PersonalTokens.MaxActive} active tokens at most: revoke one first." });
        var secret = PersonalTokens.NewSecret();
        var token = new PersonalToken
        {
            Username = Me, DisplayName = MyDisplay, Name = name, Hash = PersonalTokens.HashOf(secret),
            ExpiresAt = DateTime.UtcNow.AddDays(days)
        };
        db.PersonalTokens.Add(token);
        await db.SaveChangesAsync();
        logger.LogInformation("Personal token {TokenId} created by {Username}, {Days} days", token.Id, Me, days);
        return Ok(new CreatedPersonalToken(PersonalTokenView.From(token), secret));
    }

    [HttpDelete("api/me/tokens/{id:int}")]
    [Authorize(Policy = "User")]
    public Task<IActionResult> RevokeMine(int id) => RevokeAsync(id, mine: true);

    [HttpGet("api/admin/tokens")]
    [Authorize(Policy = "Admin")]
    public async Task<List<PersonalTokenView>> All() =>
        (await Active().OrderBy(t => t.Username).ThenByDescending(t => t.CreatedAt).ToListAsync()).Select(PersonalTokenView.From).ToList();

    [HttpDelete("api/admin/tokens/{id:int}")]
    [Authorize(Policy = "Admin")]
    public Task<IActionResult> Revoke(int id) => RevokeAsync(id, mine: false);

    private async Task<IActionResult> RevokeAsync(int id, bool mine)
    {
        var token = await db.PersonalTokens.FirstOrDefaultAsync(t => t.Id == id && t.RevokedAt == null);
        // Another account's token is "not found" for its presumed holder.
        if (token is null || (mine && !string.Equals(token.Username, Me, StringComparison.OrdinalIgnoreCase))) return NotFound();
        (token.RevokedAt, token.RevokedBy) = (DateTime.UtcNow, Me);
        await db.SaveChangesAsync();
        logger.LogInformation("Personal token {TokenId} of {Owner} revoked by {Username}", token.Id, token.Username, Me);
        return NoContent();
    }
}
