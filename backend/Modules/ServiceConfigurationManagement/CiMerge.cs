using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// CMA-05: merge of two CIs of the same perimeter and the same environment. The links, the relationships and the
/// staging assets reconciled with the duplicate are carried over to the CI kept, without a link or relationship to
/// itself or twice; the duplicate becomes Retired, reason "Merged into &lt;reference&gt;"; a "Merge" line is written in
/// the log of both, as for the merge of duplicates in Administration (ADM-41), which does not handle CIs.
/// </summary>
public static class CiMerge
{
    private const string Retired = "Retired";
    /// <summary>Audit log action, that of the merge of duplicates in Administration (ADM-41).</summary>
    public const string Fusion = "Merge";

    /// <summary>Why two CIs cannot be merged: message (400), or null.</summary>
    public static string? Refusal(ConfigurationItem a, ConfigurationItem? b) => b switch
    {
        null => "Merge: the other CI cannot be found.",
        _ when b.Id == a.Id => "A CI is not merged with itself.",
        _ when a.PerimeterId != b.PerimeterId => "Merge refused: the two CIs are in two different perimeters.",
        _ when a.Environment != b.Environment => $"Merge refused: the two CIs are in two different environments ({a.Environment}, {b.Environment}).",
        _ when a.Status == Retired || b.Status == Retired => "Merge refused: a retired CI is no longer merged.",
        _ => null,
    };

    /// <summary>OPT-14: a merge proposal names, by its identifier, another CI that can be merged with the targeted CI.</summary>
    public static async Task<string?> ValidateAsync(AppDbContext db, object target, string value) =>
        int.TryParse(value, out var id)
            ? Refusal((ConfigurationItem)target, await db.ConfigurationItems.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id))
            : $"Merge: invalid CI identifier “{value}”.";

    public record Outcome(int Links, int Relations, int Assets, int Expired);

    /// <summary>
    /// Carries over to <paramref name="keep"/> what names <paramref name="duplicate"/>, then retires the duplicate. A link
    /// or a relationship that would become a link of the CI to itself, or that already exists on the CI kept, disappears
    /// with the duplicate. The proposals still open on the duplicate expire: there is nothing left to decide. The log
    /// traces each link and each relationship removed and added, the duplicate's transition and the merge on both CIs.
    /// </summary>
    /// <param name="decided">The proposal decided by this merge, which does not expire.</param>
    public static async Task<Outcome> RunAsync(AppDbContext db, ConfigurationItem keep, ConfigurationItem duplicate, int decided, string by,
        string byDisplay)
    {
        // Links to the other practices (incidents, changes, services…), in their original direction.
        var links = await db.ItemLinks.Where(l => (l.FromType == "ci" && l.FromId == duplicate.Id) || (l.ToType == "ci" && l.ToId == duplicate.Id))
            .ToListAsync();
        var linked = (await db.ItemLinks.AsNoTracking()
                .Where(l => (l.FromType == "ci" && l.FromId == keep.Id) || (l.ToType == "ci" && l.ToId == keep.Id)).ToListAsync())
            .Select(l => l.FromType == "ci" && l.FromId == keep.Id ? (l.ToType, l.ToId) : (l.FromType, l.FromId)).ToHashSet();
        var movedLinks = 0;
        foreach (var l in links)
        {
            var fromDuplicate = l.FromType == "ci" && l.FromId == duplicate.Id;
            var end = fromDuplicate ? (l.ToType, l.ToId) : (l.FromType, l.FromId);
            db.ItemLinks.Remove(l);
            if (end == ("ci", keep.Id) || !linked.Add(end)) continue;
            db.ItemLinks.Add(new ItemLink
            {
                FromType = l.FromType, FromId = fromDuplicate ? keep.Id : l.FromId, ToType = l.ToType, ToId = fromDuplicate ? l.ToId : keep.Id,
                CreatedBy = by,
            });
            movedLinks++;
        }

        // Relationships between CIs (CFG-03: neither to itself, nor twice with the same source, target and type).
        var relations = await db.CiRelationships.Where(r => r.SourceId == duplicate.Id || r.TargetId == duplicate.Id).ToListAsync();
        var related = (await db.CiRelationships.AsNoTracking().Where(r => r.SourceId == keep.Id || r.TargetId == keep.Id).ToListAsync())
            .Select(r => (r.SourceId, r.TargetId, r.Type)).ToHashSet();
        var movedRelations = 0;
        foreach (var r in relations)
        {
            var (source, target) = (r.SourceId == duplicate.Id ? keep.Id : r.SourceId, r.TargetId == duplicate.Id ? keep.Id : r.TargetId);
            db.CiRelationships.Remove(r);
            if (source == target || !related.Add((source, target, r.Type))) continue;
            db.CiRelationships.Add(new CiRelationship { SourceId = source, TargetId = target, Type = r.Type });
            movedRelations++;
        }

        // Staging assets reconciled with the duplicate, or that proposed it (CFG-41).
        var assets = await db.DiscoveredAssets.Where(a => a.MatchedCiId == duplicate.Id).ToListAsync();
        foreach (var a in assets) a.MatchedCiId = keep.Id;

        var now = DateTime.UtcNow;
        duplicate.Status = Retired;
        // CFG-48: a retired application has the "Retired" life cycle.
        if (duplicate.AppLifecycle is not null) duplicate.AppLifecycle = CiRules.LifecycleByStatus[Retired][0];
        (duplicate.UpdatedAt, keep.UpdatedAt) = (now, now);
        await db.SaveChangesAsync();

        var key = duplicate.Id.ToString();
        var open = await db.Proposals.Where(p => p.Id != decided && p.Status == Proposal.Open && p.TargetType == "ci"
            && (p.TargetId == duplicate.Id || (p.Field == ProposalFields.Merge && p.After == key))).ToListAsync();
        foreach (var p in open)
        {
            (p.Status, p.DecidedAt, p.DecidedBy) = (Proposal.Expired, now, "Operating system");
            await ProposalDecisions.CountAsync(db, p, Proposal.Expired);
        }
        // Like the merge of duplicates in Administration (ADM-41): a "Merge" line on each of the two.
        AuditEntry Trace(ConfigurationItem ci, string text) => new()
        {
            EntityType = "ci", EntityId = ci.Id, Reference = ci.Reference, Action = Fusion, NewValue = text, Author = by,
            AuthorDisplayName = byDisplay, At = now, Origin = AuditEntry.AssistedCmdb,
        };
        db.AuditEntries.Add(Trace(keep, $"{duplicate.Reference} “{duplicate.Title}” merged here: {movedLinks} link(s), {movedRelations} relationship(s), "
                                         + $"{assets.Count} staging area asset(s) carried over."));
        db.AuditEntries.Add(Trace(duplicate, $"Merged into {keep.Reference} “{keep.Title}”."));
        await db.SaveChangesAsync();
        return new Outcome(movedLinks, movedRelations, assets.Count, open.Count);
    }
}

/// <summary>Decision on a merge: the CI kept, one of the two of the proposal.</summary>
public record MergeInput(int? KeepId);

/// <summary>
/// CMA-05: accepting a merge proposal, by choosing the CI kept (the proposal suggests the second one, the one it
/// names). Reserved to the manager of the perimeter: the merge retires a CI (CFG-12). Refused between two perimeters
/// or two environments, or if one of the CIs is retired (400); stale if one of them has changed since (409). Keeping
/// the suggested CI accepts the proposal; keeping the other corrects it. Rejection goes through the common proposal
/// route (OPT-15). With the assisted CMDB switched off, the route does not exist (OPT-04).
/// </summary>
[ApiController]
[Route("api/assisted-cmdb/proposals")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedCmdb)]
public class AssistedCmdbMergeController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    [HttpPost("{id:int}/merge")]
    public async Task<IActionResult> Merge(int id, MergeInput input)
    {
        var p = await db.Proposals.FirstOrDefaultAsync(x => x.Id == id && x.Feature == FeatureCatalog.AssistedCmdb && x.TargetType == "ci"
            && x.Field == ProposalFields.Merge && x.Status == Proposal.Open);
        var otherId = int.TryParse(p?.After, out var o) ? o : 0;
        var pair = p is null ? [] : await db.ConfigurationItems.Where(c => c.Id == p.TargetId || c.Id == otherId).ToListAsync();
        var target = pair.FirstOrDefault(c => c.Id == p?.TargetId);
        var scope = await access.GetAsync();
        if (p is null || target is null || !scope.Sees(target.PerimeterId)) return NotFound(new { message = "Proposal not found or already decided." });
        if (!scope.ManagerOn(target.PerimeterId)) return Forbid();
        if (input.KeepId != target.Id && input.KeepId != otherId)
            return BadRequest(new { message = "Choose the CI to keep among the two of the proposal." });
        var other = pair.FirstOrDefault(c => c.Id == otherId);
        if (CiMerge.Refusal(target, other) is { } refusal) return BadRequest(new { message = refusal });
        if (target.UpdatedAt > p.CreatedAt || other!.UpdatedAt > p.CreatedAt)
            return Conflict(new { message = $"Outdated proposal: {target.Reference} or {other!.Reference} has been changed since; it will be recomputed." });

        var (keep, duplicate) = input.KeepId == target.Id ? (target, other) : (other, target);
        var me = User.Identity?.Name ?? "";
        var display = User.FindFirst("displayName")?.Value ?? me;
        // The reason comes with the duplicate's transition in the log (CMA-05); the origin, with all its lines (OPT-08).
        HttpContext.Items[AuditInterceptor.ReasonKey] = $"Merged into {keep.Reference}";
        await using var tx = await db.Database.BeginTransactionAsync();
        CiMerge.Outcome outcome;
        using (AuditOrigin.Use(AuditEntry.AssistedCmdb))
            outcome = await CiMerge.RunAsync(db, keep, duplicate, p.Id, me, display);
        await ProposalDecisions.DecideAsync(db, p, keep.Id == otherId ? Proposal.Accepted : Proposal.Corrected, keep.Id.ToString(), display);
        await tx.CommitAsync();
        return Ok(new
        {
            Kept = new { keep.Id, keep.Reference, keep.Title }, Retired = new { duplicate.Id, duplicate.Reference, duplicate.Title },
            outcome.Links, outcome.Relations, outcome.Assets,
        });
    }
}

/// <summary>
/// CMA-06: pairs of a perimeter whose merge was rejected, which the container no longer submits to the model:
/// <c>[[a, b]]</c>, <c>a &lt; b</c>, as long as the decision is kept (13 months, OPT-17).
/// </summary>
[ApiController]
[Route("internal/assisted-cmdb/declined-pairs")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedCmdb)]
public class InternalAssistedCmdbPairsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int perimeter)
    {
        var rows = await db.Proposals.AsNoTracking().Where(p => p.Feature == FeatureCatalog.AssistedCmdb && p.TargetType == "ci"
            && p.Field == ProposalFields.Merge && p.PerimeterId == perimeter && p.Status == Proposal.Rejected).Select(p => new { p.TargetId, p.After })
            .ToListAsync();
        return Ok(rows.Select(r => int.TryParse(r.After, out var other) ? new[] { Math.Min(r.TargetId, other), Math.Max(r.TargetId, other) } : null)
            .OfType<int[]>().DistinctBy(x => (x[0], x[1])).OrderBy(x => x[0]).ThenBy(x => x[1]));
    }
}
