using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// CMA-02, CMA-09: relationship proposed by the assisted CMDB between two existing CIs, "&lt;target&gt;|&lt;type&gt;" on the
/// source CI. Neither to itself, nor outside the list, nor already existing (CFG-03), nor with a retired CI (CFG-14), nor between two perimeters.
/// </summary>
public static class CiRelate
{
    public record Value(int Target, string Type);

    public static Value? Parse(string? value) =>
        value?.Split('|', 2) is [var id, var type] && int.TryParse(id, out var target) ? new Value(target, type) : null;

    public static string Format(int target, string type) => $"{target}|{type}";

    /// <summary>Why this relationship cannot be proposed or created: message, or null.</summary>
    public static async Task<string?> RefusalAsync(AppDbContext db, ConfigurationItem source, ConfigurationItem? target, string type)
    {
        if (!CiRelationship.Types.Contains(type))
            return $"Unknown relationship type: “{type}”. Values: {string.Join(", ", CiRelationship.Types)}.";
        if (target is null) return "Relationship: the target CI cannot be found.";
        if (target.Id == source.Id) return "A CI cannot be linked to itself.";
        if (target.PerimeterId != source.PerimeterId) return "Relationship refused: the two CIs are in two different perimeters.";
        if (source.Status == "Retired" || target.Status == "Retired") return "A retired CI can no longer be linked.";
        if (await db.CiRelationships.AnyAsync(r => r.SourceId == source.Id && r.TargetId == target.Id && r.Type == type))
            return "This relationship already exists.";
        // CAR-03: a data relationship goes from an application to data, which have at most one owner.
        if (await CiRelationship.DataRefusalAsync(db, source, target, type) is { } refusal) return refusal.Message;
        return null;
    }

    /// <summary>OPT-14: when submitted, the proposed relationship must be possible to create.</summary>
    public static async Task<string?> ValidateAsync(AppDbContext db, object source, string value) =>
        Parse(value) is { } v
            ? await RefusalAsync(db, (ConfigurationItem)source, await db.ConfigurationItems.AsNoTracking().FirstOrDefaultAsync(c => c.Id == v.Target), v.Type)
            : $"Relationship: expected value “<target CI identifier>|<type>”, received “{value}”.";
}

/// <summary>Decision on a relationship: its type, corrected if needed; absent, the one proposed.</summary>
public record RelateInput(string? Type);

/// <summary>
/// CMA-02, CMA-03: accepting a proposed relationship, keeping or correcting its type. By a user who sees both CIs
/// (PER-08), as for relating by hand; the relationship is created with the CMDB rules (CFG-03, CFG-14) and its log
/// carries the origin "Assisted CMDB" (OPT-08). The proposed type accepts the proposal, another one corrects it. Stale
/// if one of the two CIs has changed since (409); rejection goes through the common route (OPT-15). With the assisted
/// CMDB switched off, the route does not exist.
/// </summary>
[ApiController]
[Route("api/assisted-cmdb/proposals")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedCmdb)]
public class AssistedCmdbRelateController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    [HttpPost("{id:int}/relate")]
    public async Task<IActionResult> Relate(int id, RelateInput input)
    {
        var p = await db.Proposals.FirstOrDefaultAsync(x => x.Id == id && x.Feature == FeatureCatalog.AssistedCmdb && x.TargetType == "ci"
            && x.Field == ProposalFields.Relation && x.Status == Proposal.Open);
        var proposed = CiRelate.Parse(p?.After);
        var pair = p is null || proposed is null ? []
            : await db.ConfigurationItems.Where(c => c.Id == p.TargetId || c.Id == proposed.Target).ToListAsync();
        var source = pair.FirstOrDefault(c => c.Id == p?.TargetId);
        var target = pair.FirstOrDefault(c => c.Id == proposed?.Target);
        var scope = await access.GetAsync();
        if (p is null || proposed is null || source is null || !scope.Sees(source.PerimeterId))
            return NotFound(new { message = "Proposal not found or already decided." });
        // PER-08: relating requires seeing both CIs.
        if (target is not null && !scope.Sees(target.PerimeterId)) return BadRequest(new { message = "Relationship: the target CI cannot be found." });
        var type = string.IsNullOrWhiteSpace(input.Type) ? proposed.Type : input.Type.Trim();
        if (await CiRelate.RefusalAsync(db, source, target, type) is { } refusal)
            return refusal == "This relationship already exists." ? Conflict(new { message = refusal }) : BadRequest(new { message = refusal });
        if (source.UpdatedAt > p.CreatedAt || target!.UpdatedAt > p.CreatedAt)
            return Conflict(new { message = $"Outdated proposal: {source.Reference} or {target!.Reference} has been changed since; it will be recomputed." });

        var relation = new CiRelationship { SourceId = source.Id, TargetId = target.Id, Type = type };
        db.CiRelationships.Add(relation);
        using (AuditOrigin.Use(AuditEntry.AssistedCmdb))
            await db.SaveChangesAsync();
        var final = CiRelate.Format(target.Id, type);
        await ProposalDecisions.DecideAsync(db, p, final == p.After ? Proposal.Accepted : Proposal.Corrected, final,
            User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "");
        return Ok(new { relation.Id, relation.Type, Target = new { target.Id, target.Reference, target.Title } });
    }
}
