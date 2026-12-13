using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAloha.Api.Core.Auth;

namespace SAloha.Api.Core.Directory;

[ApiController]
[Route("api/directory")]
[Authorize(Policy = "User")]
public class DirectoryController(LdapService ldap, ILogger<DirectoryController> logger) : ControllerBase
{
    /// <summary>Search for AD users and groups (RACI picker).</summary>
    [HttpGet("search")]
    public async Task<ActionResult<List<DirectoryEntry>>> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2) return new List<DirectoryEntry>();
        try { return await ldap.SearchAsync(q.Trim()); }
        catch (DirectoryUnavailableException ex)
        {
            // R6: an explicit 503 rather than a 500 error.
            logger.LogError(ex, "Search impossible: directory unreachable");
            return StatusCode(503, new { message = "Directory unreachable: searching for people and groups is impossible for now." });
        }
    }
}
