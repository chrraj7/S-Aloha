using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// CMA-08: staging help. For a To reconcile asset that CFG-41 has not reconciled with any CI, or In conflict, the assisted
/// CMDB proposes a candidate CI (<c>matchedCiId</c>) or a type for the creation (<c>ciType</c>), with its reason; the
/// proposal is shown on the asset's record, and the decision stays that of the reconciliation (CFG-40): reconciling,
/// creating or ignoring decides the open proposals of the asset (accepted if the decision follows them, corrected
/// otherwise, rejected if the asset is ignored).
/// </summary>
public static class AssistedStaging
{
    public const string Candidate = "matchedCiId", Type = "ciType";

    /// <summary>OPT-14: a candidate CI exists, from the asset's perimeter, can be reconciled with an asset (server or device), and is not retired.</summary>
    public static async Task<string?> ValidateCandidateAsync(AppDbContext db, object target, string value)
    {
        var asset = (DiscoveredAsset)target;
        var ci = int.TryParse(value, out var id) ? await db.ConfigurationItems.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id) : null;
        if (ci is null || ci.PerimeterId != asset.PerimeterId) return $"Candidate CI unknown or outside the asset's perimeter: “{value}”.";
        if (ci.Status == "Retired") return $"{ci.Reference} is retired: it can no longer be reconciled (CFG-14).";
        if (!ConfigurationItem.HardwareTypes.Contains(ci.CiType)) return $"{ci.Reference} is of type {ci.CiType}: an asset is reconciled with a server or a device.";
        return null;
    }

    /// <summary>
    /// CFG-40: the manager's decision on the asset decides its open proposals. Reconciled with an existing CI: the proposed
    /// candidate CI is accepted if it is that one, corrected otherwise; a proposed type is corrected (no creation).
    /// Created: the proposed type is accepted if it is that of the created CI, corrected otherwise; a candidate CI is
    /// corrected. Ignored: rejected.
    /// </summary>
    public static async Task DecideAsync(AppDbContext db, DiscoveredAsset asset, string action, ConfigurationItem? ci, string by)
    {
        var open = await db.Proposals.Where(p => p.Feature == FeatureCatalog.AssistedCmdb && p.TargetType == "asset" && p.TargetId == asset.Id
            && p.Status == Proposal.Open).ToListAsync();
        foreach (var p in open)
        {
            var final = p.Field == Candidate ? (action == "update" ? ci?.Id.ToString() : null) : (action == "create" ? ci?.CiType : null);
            var status = action == "ignore" ? Proposal.Rejected : final == p.After ? Proposal.Accepted : Proposal.Corrected;
            await ProposalDecisions.DecideAsync(db, p, status, action == "ignore" ? null : final, by);
        }
    }
}

public record StagingProposalView(int Id, string Field, string? Before, string After, string Reasons, DateTime CreatedAt, bool Stale,
    CmdbCiRef? Candidate);

/// <summary>
/// CMA-08: open assisted CMDB proposals on a staging asset, for the asset's record (managers of the perimeter, like
/// the staging area); a candidate CI is described there. Rejecting without deciding on the asset: its own route. With
/// the assisted CMDB switched off, the routes do not exist (OPT-04).
/// </summary>
[ApiController]
[Route("api/discovery/staging/{id:int}/proposals")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedCmdb)]
public class AssistedStagingController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    private async Task<DiscoveredAsset?> ManagedAsync(int id)
    {
        var asset = await db.DiscoveredAssets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        return asset is not null && (await access.GetAsync()).ManagerOn(asset.PerimeterId) ? asset : null;
    }

    [HttpGet]
    public async Task<IActionResult> List(int id)
    {
        if (await ManagedAsync(id) is not { } asset) return NotFound();
        var proposals = await db.Proposals.AsNoTracking().Where(p => p.Feature == FeatureCatalog.AssistedCmdb && p.TargetType == "asset"
            && p.TargetId == id && p.Status == Proposal.Open).OrderBy(p => p.Id).ToListAsync();
        var ids = proposals.Where(p => p.Field == AssistedStaging.Candidate).Select(p => int.TryParse(p.After, out var c) ? c : 0).ToList();
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id) && c.PerimeterId == asset.PerimeterId)
            .ToDictionaryAsync(c => c.Id, c => new CmdbCiRef(c.Id, c.Reference, c.Title));
        return Ok(proposals.Select(p => new StagingProposalView(p.Id, p.Field, p.Before, p.After, p.Reasons, p.CreatedAt, asset.LastSeenAt > p.CreatedAt,
            p.Field == AssistedStaging.Candidate && int.TryParse(p.After, out var c) ? cis.GetValueOrDefault(c) : null)));
    }

    [HttpPost("{proposalId:int}/reject")]
    public async Task<IActionResult> Reject(int id, int proposalId)
    {
        if (await ManagedAsync(id) is null) return NotFound();
        var p = await db.Proposals.FirstOrDefaultAsync(x => x.Id == proposalId && x.Feature == FeatureCatalog.AssistedCmdb && x.TargetType == "asset"
            && x.TargetId == id && x.Status == Proposal.Open);
        if (p is null) return NotFound(new { message = "Proposal not found or already decided." });
        await ProposalDecisions.DecideAsync(db, p, Proposal.Rejected, null, User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "");
        return NoContent();
    }
}

/// <summary>
/// CMA-08, OPT-13: at the end of a discovery task (<c>discovery.finished</c>), the container reads the task and the
/// assets it leaves in the staging area without reconciliation: To reconcile without a CI, or In conflict. Without the
/// "Analyse with the assisted CMDB" option, or with the staging help switched off by the Admin (CMA-12), the list is empty.
/// </summary>
[ApiController]
[Route("internal/discovery/staging")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedCmdb)]
public class InternalStagingController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int job)
    {
        var j = await db.Set<DiscoveryJob>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == job);
        if (j is null) return NotFound();
        var help = j.AssistedCmdb && (await AssistedCmdbSettings.ReadAsync(db, HttpContext.RequestAborted)).StagingHelp;
        var assets = !help ? [] : await db.DiscoveredAssets.AsNoTracking()
            .Where(a => a.JobId == job && a.PerimeterId == j.PerimeterId
                && ((a.Status == DiscoveredAsset.ToReconcile && a.MatchedCiId == null) || a.Status == DiscoveredAsset.InConflict))
            .OrderBy(a => a.Id).Take(500).ToListAsync();
        return Ok(new
        {
            Job = new { j.Id, j.PerimeterId, j.AssistedCmdb, j.LastStatus },
            Assets = assets.Select(a => new
            {
                a.Id, a.PerimeterId, a.Status, a.Hostname, a.IpAddress, a.MacAddress, a.SerialNumber, a.Vendor, a.Model, a.DetectedOs, a.DetectedType,
                a.OpenPorts, a.Sources, a.InDirectory, a.MatchedCiId,
            }),
        });
    }
}
