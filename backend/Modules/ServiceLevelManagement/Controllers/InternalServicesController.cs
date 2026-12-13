using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Modules.ServiceLevelManagement;

/// <summary>
/// OPT-13: the service catalogue, in the view of the public API (ADR-0016), for the
/// <c>features</c> container: status (a service voted for must be In service, TRI-03) and criticality
/// (TRI-04). The catalogue is readable across the whole organisation (ADR-0014 D2): no perimeter filter.
/// </summary>
[ApiController]
[Route("internal/services")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedTriage, FeatureCatalog.AssistedCmdb)]
public class InternalServicesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok((await db.Services.AsNoTracking().Include(s => s.Agreements).OrderBy(s => s.Id).ToListAsync()).Select(ItServiceView.From));
}
