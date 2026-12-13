using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Controllers;

/// <summary>
/// CFG-55: relationships proposed by discovery. The manager of the perimeter accepts them —
/// the relationship then enters the CMDB, under the rules of relationships entered by hand
/// (CFG-14) — or sets them aside; nothing enters the CMDB without their decision.
/// </summary>
[ApiController]
[Route("api/discovery/relations")]
[Authorize(Policy = "User")]
public class RelationProposalsController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private async Task<IQueryable<RelationProposal>?> ManagedAsync()
    {
        var scope = await access.GetAsync();
        if (scope.Global) return db.RelationProposals;
        var ids = scope.ManagedIds.ToList();
        return ids.Count == 0 ? null : db.RelationProposals.Where(r => ids.Contains(r.PerimeterId));
    }

    // MatchedCiId is only reset at the next scan: a CI moved in the meantime to a perimeter
    // the caller does not see must not be described (PER-05).
    private static object Side(DiscoveredAsset a, PerimeterScope scope) => new
    {
        a.Id, a.Hostname, a.IpAddress, a.Status,
        Ci = a.MatchedCi is null || !scope.Sees(a.MatchedCi.PerimeterId) ? null
            : new { a.MatchedCi.Id, a.MatchedCi.Reference, a.MatchedCi.Title, a.MatchedCi.Status }
    };

    /// <summary>
    /// Both assets reconciled with non-retired CIs of the proposal's perimeter: the relationship can
    /// enter the CMDB (PER-07: a moved CI is no longer related from its former perimeter).
    /// </summary>
    private static bool Ready(RelationProposal r) =>
        r.SourceAsset?.MatchedCi is { Status: not "Retired" } s && r.TargetAsset?.MatchedCi is { Status: not "Retired" } t
        && s.PerimeterId == r.PerimeterId && t.PerimeterId == r.PerimeterId
        && r.SourceAsset.Status == DiscoveredAsset.Reconciled && r.TargetAsset.Status == DiscoveredAsset.Reconciled;

    private static object View(RelationProposal r, PerimeterScope scope) => new
    {
        r.Id, r.PerimeterId, r.Type, r.Reason, r.Status, r.CreatedAt, r.LastSeenAt, r.DecidedAt, r.DecidedBy, r.RelationId,
        Source = Side(r.SourceAsset!, scope), Target = Side(r.TargetAsset!, scope), Ready = Ready(r)
    };

    private static IQueryable<RelationProposal> WithAssets(IQueryable<RelationProposal> q) =>
        q.Include(r => r.SourceAsset).ThenInclude(a => a!.MatchedCi).Include(r => r.TargetAsset).ThenInclude(a => a!.MatchedCi);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] int? asset = null)
    {
        if (await ManagedAsync() is not { } query) return Forbid();
        if (!string.IsNullOrEmpty(status)) query = query.Where(r => r.Status == status);
        if (asset is not null) query = query.Where(r => r.SourceAssetId == asset || r.TargetAssetId == asset);
        var list = await WithAssets(query.AsNoTracking()).OrderByDescending(r => r.LastSeenAt).Take(500).ToListAsync();
        var scope = await access.GetAsync();
        return Ok(list.Select(r => View(r, scope)));
    }

    [HttpPost("{id:int}/accept")]
    public async Task<IActionResult> Accept(int id)
    {
        if (await ManagedAsync() is not { } query) return Forbid();
        var r = await WithAssets(query).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        if (r.Status != RelationProposal.Proposed) return BadRequest(new { message = $"Proposal already {r.Status.ToLowerInvariant()}." });
        if (!Ready(r))
            return BadRequest(new { message = "First reconcile both assets with their CIs (not retired): the relationship links CIs of the CMDB." });
        var (source, target) = (r.SourceAsset!.MatchedCi!, r.TargetAsset!.MatchedCi!);
        if (source.Id == target.Id) return BadRequest(new { message = "Both assets are reconciled with the same CI." });
        var relation = await db.CiRelationships.FirstOrDefaultAsync(x => x.SourceId == source.Id && x.TargetId == target.Id && x.Type == r.Type);
        if (relation is null)
        {
            relation = new CiRelationship { SourceId = source.Id, TargetId = target.Id, Type = r.Type };
            db.CiRelationships.Add(relation);
            await db.SaveChangesAsync();
        }
        (r.Status, r.RelationId, r.DecidedAt, r.DecidedBy) = (RelationProposal.Accepted, relation.Id, DateTime.UtcNow, User.Identity?.Name);
        await db.SaveChangesAsync();
        return Ok(View(r, await access.GetAsync()));
    }

    [HttpPost("{id:int}/dismiss")]
    public async Task<IActionResult> Dismiss(int id)
    {
        if (await ManagedAsync() is not { } query) return Forbid();
        var r = await WithAssets(query).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        if (r.Status != RelationProposal.Proposed) return BadRequest(new { message = $"Proposal already {r.Status.ToLowerInvariant()}." });
        (r.Status, r.DecidedAt, r.DecidedBy) = (RelationProposal.Dismissed, DateTime.UtcNow, User.Identity?.Name);
        await db.SaveChangesAsync();
        return Ok(View(r, await access.GetAsync()));
    }
}
