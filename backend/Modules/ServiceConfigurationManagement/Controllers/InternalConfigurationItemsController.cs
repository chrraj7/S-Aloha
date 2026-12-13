using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// OPT-13: CIs by their identifiers, in the view of the public API (ADR-0016), for the <c>features</c>
/// container: the criticality of the CIs linked to an incident (TRI-04). The identifiers come from the
/// incident handled or from the agent's form, who sees them. Or, for an assisted CMDB analysis
/// (CMA-01), the CIs of a perimeter, page after page (<c>?perimeter=&amp;after=</c>).
/// </summary>
[ApiController]
[Route("internal/configuration-items")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedTriage, FeatureCatalog.AssistedCmdb)]
public class InternalConfigurationItemsController(AppDbContext db, IFeatureGate gate) : ControllerBase
{
    public const int MaxIds = 50;

    /// <summary>CMA-01: a page of the CIs of a perimeter, retired CIs excluded, by increasing identifier.</summary>
    public const int PageSize = 200;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? ids, [FromQuery] int? perimeter, [FromQuery] int after = 0)
    {
        if (perimeter is { } p)
        {
            // Going through a perimeter is only allowed to the assisted CMDB, enabled (OPT-04): triage only reads named CIs.
            if (!await gate.IsEnabledAsync(FeatureCatalog.AssistedCmdb, HttpContext.RequestAborted)) return StatusCode(StatusCodes.Status403Forbidden);
            var page = await db.ConfigurationItems.AsNoTracking().AsSplitQuery()
                .Include(c => c.Outgoing).ThenInclude(r => r.Target)
                .Include(c => c.Incoming).ThenInclude(r => r.Source)
                .Where(c => c.PerimeterId == p && c.Status != "Retired" && c.Id > after).OrderBy(c => c.Id).Take(PageSize).ToListAsync();
            return Ok(page.Select(ConfigurationItemView.From));
        }
        var wanted = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => int.TryParse(v, out var id) ? id : 0).Where(id => id > 0).Distinct().ToList();
        if (wanted.Count > MaxIds) return BadRequest(new { message = $"{MaxIds} identifiers at most." });
        if (wanted.Count == 0) return Ok(Array.Empty<ConfigurationItemView>());
        var items = await db.ConfigurationItems.AsNoTracking().AsSplitQuery()
            .Include(c => c.Outgoing).ThenInclude(r => r.Target)
            .Include(c => c.Incoming).ThenInclude(r => r.Source)
            .Where(c => wanted.Contains(c.Id)).OrderBy(c => c.Id).ToListAsync();
        return Ok(items.Select(ConfigurationItemView.From));
    }
}
