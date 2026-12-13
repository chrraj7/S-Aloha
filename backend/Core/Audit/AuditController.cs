using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Core.Audit;

/// <summary>
/// History of a record (SOC-20), from newest to oldest. It follows the visibility of the record
/// (PER-05): outside one's perimeters, 404. Types that are not records (perimeters, settings)
/// fall to the Admin.
/// </summary>
[ApiController]
[Route("api/audit")]
[Authorize(Policy = "User")]
public class AuditController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string type, [FromQuery] int id)
    {
        var scope = await access.GetAsync();
        if (!scope.Global)
        {
            var kind = ItemLinks.ByType(type);
            var target = kind is null ? null : await kind.Query(db).FirstOrDefaultAsync(t => t.Id == id);
            if (target is null || !scope.Sees(target)) return NotFound();
        }
        return Ok(await db.AuditEntries.AsNoTracking()
            .Where(a => a.EntityType == type && a.EntityId == id)
            .OrderByDescending(a => a.At).ThenByDescending(a => a.Id)
            .Select(a => AuditEntryView.From(a)).ToListAsync());
    }
}

/// <summary>Retention of the log: 3 years by default (Audit:RetentionYears), daily purge.</summary>
public class AuditRetention(IServiceScopeFactory scopes, IConfiguration config, ILogger<AuditRetention> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var years = config.GetValue("Audit:RetentionYears", 3);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var limit = DateTime.UtcNow.AddYears(-years);
                var purged = await db.AuditEntries.Where(a => a.At < limit).ExecuteDeleteAsync(ct);
                if (purged > 0) logger.LogInformation("Audit log: {Count} lines older than {Years} years purged.", purged, years);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Audit log: purge failed.");
            }
            await Task.Delay(TimeSpan.FromDays(1), ct);
        }
    }
}
