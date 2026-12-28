using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Data;
using Tafarina.Api.Core.Features;

namespace Tafarina.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// OPT-13 : des CI par leurs identifiants, dans la vue de l'API publique (ADR-0016), pour le conteneur
/// <c>features</c> : la criticité des CI reliés à un incident (TRI-04). Les identifiants viennent de
/// l'incident traité ou du formulaire de l'agent, qui les voit. Ou, pour une analyse de la CMDB assistée
/// (CMA-01), les CI d'un périmètre, page après page (<c>?perimeter=&amp;after=</c>).
/// </summary>
[ApiController]
[Route("internal/configuration-items")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedTriage, FeatureCatalog.AssistedCmdb)]
public class InternalConfigurationItemsController(AppDbContext db, IFeatureGate gate) : ControllerBase
{
    public const int MaxIds = 50;

    /// <summary>CMA-01 : une page des CI d'un périmètre, hors CI retirés, par identifiant croissant.</summary>
    public const int PageSize = 200;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? ids, [FromQuery] int? perimeter, [FromQuery] int after = 0)
    {
        if (perimeter is { } p)
        {
            // Parcourir un périmètre n'est permis qu'à la CMDB assistée, activée (OPT-04) : le tri ne lit que des CI désignés.
            if (!await gate.IsEnabledAsync(FeatureCatalog.AssistedCmdb, HttpContext.RequestAborted)) return StatusCode(StatusCodes.Status403Forbidden);
            var page = await db.ConfigurationItems.AsNoTracking().AsSplitQuery()
                .Include(c => c.Outgoing).ThenInclude(r => r.Target)
                .Include(c => c.Incoming).ThenInclude(r => r.Source)
                .Where(c => c.PerimeterId == p && c.Status != "Retiré" && c.Id > after).OrderBy(c => c.Id).Take(PageSize).ToListAsync();
            return Ok(page.Select(ConfigurationItemView.From));
        }
        var wanted = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => int.TryParse(v, out var id) ? id : 0).Where(id => id > 0).Distinct().ToList();
        if (wanted.Count > MaxIds) return BadRequest(new { message = $"{MaxIds} identifiants au plus." });
        if (wanted.Count == 0) return Ok(Array.Empty<ConfigurationItemView>());
        var items = await db.ConfigurationItems.AsNoTracking().AsSplitQuery()
            .Include(c => c.Outgoing).ThenInclude(r => r.Target)
            .Include(c => c.Incoming).ThenInclude(r => r.Source)
            .Where(c => wanted.Contains(c.Id)).OrderBy(c => c.Id).ToListAsync();
        return Ok(items.Select(ConfigurationItemView.From));
    }
}
