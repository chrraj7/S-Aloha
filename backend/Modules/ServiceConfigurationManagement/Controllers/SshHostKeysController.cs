using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Controllers;

/// <summary>
/// CFG-53: SSH host keys kept at first contact. Managers see those of their perimeters,
/// changed keys included; only the Admin accepts a new key or forgets a host (the next key
/// will then be kept as at first contact).
/// </summary>
[ApiController]
[Route("api/discovery/ssh-host-keys")]
[Authorize(Policy = "User")]
public class SshHostKeysController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private static object View(SshHostKey k) => new
    {
        k.Id, k.PerimeterId, k.Protocol, k.Host, k.Port, k.Algorithm, k.Fingerprint, k.FirstSeenAt, k.LastSeenAt,
        k.PendingAlgorithm, k.PendingFingerprint, k.PendingSeenAt, k.AcceptedAt, k.AcceptedBy,
        Changed = k.PendingFingerprint != null
    };

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var scope = await access.GetAsync();
        var managed = scope.ManagedIds.ToList();
        if (!scope.Global && managed.Count == 0) return Forbid();
        var keys = await db.SshHostKeys.AsNoTracking().Where(k => scope.Global || managed.Contains(k.PerimeterId))
            .OrderByDescending(k => k.PendingFingerprint != null).ThenBy(k => k.Host).ToListAsync();
        return Ok(keys.Select(View));
    }

    /// <summary>Accepts the changed key: it becomes the trusted key of the host.</summary>
    [HttpPost("{id:int}/accept")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Accept(int id)
    {
        var key = await db.SshHostKeys.FirstOrDefaultAsync(k => k.Id == id);
        if (key is null) return NotFound();
        if (key.PendingFingerprint is null) return BadRequest(new { message = "No changed key to accept for this host." });
        (key.Algorithm, key.Fingerprint) = (key.PendingAlgorithm ?? key.Algorithm, key.PendingFingerprint);
        (key.PendingAlgorithm, key.PendingFingerprint, key.PendingSeenAt) = (null, null, null);
        (key.AcceptedAt, key.AcceptedBy) = (DateTime.UtcNow, User.Identity?.Name);
        await db.SaveChangesAsync();
        return Ok(View(key));
    }

    /// <summary>Forgets the host: its next key will be kept as at first contact.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Forget(int id)
    {
        var key = await db.SshHostKeys.FirstOrDefaultAsync(k => k.Id == id);
        if (key is null) return NotFound();
        db.SshHostKeys.Remove(key);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
