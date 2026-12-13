using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Records;

namespace SAloha.Api.Core.Features;

/// <summary>
/// OPT-14: the container submits a proposal. The API checks the feature (enabled), the target (it exists), the field
/// (proposable by this feature) and the value (closed list of the field); a proposal identical to an open proposal is
/// not created again. The "before" value is read by the API from the record, not taken from the container. An open
/// proposal that has become stale is computed again in place, like one whose value changes; a rejected or corrected
/// value is not proposed again. A proposal on a pair (merge) follows its own rules (<see cref="PairAsync"/>).
/// </summary>
[ApiController]
[Route("internal/proposals")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
public class InternalProposalsController(AppDbContext db, IFeatureGate gate) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(ProposalInput input)
    {
        var feature = FeatureCatalog.ByKey(input.Feature);
        if (feature is null || !await gate.IsEnabledAsync(feature.Key, HttpContext.RequestAborted)) return Forbid();
        var field = ProposalFields.Of(input.TargetType ?? "", input.Field ?? "");
        if (field is null || field.Feature != feature.Key)
            return BadRequest(new { message = $"Field not proposable by “{feature.Name}”: {input.TargetType}.{input.Field}." });
        var target = await ProposalFields.LoadAsync(db, field.TargetType, input.TargetId);
        if (ProposalFields.Stamp(target) is not { } record) return NotFound(new { message = "Record not found." });
        var after = input.After?.Trim() ?? "";
        if (after.Length > field.MaxLength)
            return BadRequest(new { message = $"Proposed value: {field.MaxLength / 1000},{field.MaxLength % 1000:000} characters at most." });
        if (await field.Validate(db, target!, after) is { } error) return BadRequest(new { message = error });
        if (field.Draft) return await DraftAsync(field, target!, record, after, input);
        if (field.Pair) return await PairAsync(feature.Key, field, record, after, input);
        var before = field.Read(target);
        if (string.Equals(before, after, StringComparison.Ordinal))
            return BadRequest(new { message = "The proposed value is already the record's." });
        var reasons = input.Reasons?.Trim() ?? "";
        if (reasons.Length > 1000) return BadRequest(new { message = "Reasons: 1,000 characters at most." });

        var same = db.Proposals.Where(p => p.Feature == feature.Key && p.TargetType == field.TargetType && p.TargetId == record.Id
            && p.Field == field.Name && p.After == after);
        // OPT-14: a value the agent set aside (rejected, or corrected by another value) does not come back when the
        // container computes again after a change of the record.
        if (await same.AsNoTracking().FirstOrDefaultAsync(p => p.Status == Proposal.Rejected || p.Status == Proposal.Corrected) is { } declined)
            return Ok(new { declined.Id, Created = false });
        // OPT-14: a single open proposal per feature, record and field (one line per field in the box): a new value
        // replaces the open proposal of the field, in place.
        var existing = await db.Proposals.Where(p => p.Status == Proposal.Open && p.Feature == feature.Key && p.TargetType == field.TargetType
            && p.TargetId == record.Id && p.Field == field.Name).OrderBy(p => p.Id).FirstOrDefaultAsync();
        if (existing is not null)
        {
            // OPT-15: stale (record changed since), it is computed again identically: before value, reasons, sources and
            // confidence taken over, and dated from this computation; it becomes acceptable again. A value or a reason that
            // changes (probable outage that grows) refreshes it likewise.
            if (record.UpdatedAt > existing.CreatedAt || existing.After != after || existing.Reasons != reasons)
            {
                existing.After = after;
                existing.Before = before;
                existing.Reasons = reasons;
                existing.CitedJson = JsonSerializer.Serialize((input.Cited ?? []).Take(20).ToList(), JsonSerializerOptions.Web);
                existing.Confidence = input.Confidence is { } recalculated ? Math.Clamp(recalculated, 0, 1) : null;
                existing.CreatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
            return Ok(new { existing.Id, Created = false });
        }

        var proposal = new Proposal
        {
            Feature = feature.Key, TargetType = field.TargetType, TargetId = record.Id, PerimeterId = record.PerimeterId,
            Field = field.Name, Before = before, After = after, Reasons = reasons,
            CitedJson = JsonSerializer.Serialize((input.Cited ?? []).Take(20).ToList(), JsonSerializerOptions.Web),
            Confidence = input.Confidence is { } c ? Math.Clamp(c, 0, 1) : null,
        };
        db.Proposals.Add(proposal);
        await db.SaveChangesAsync();
        return StatusCode(StatusCodes.Status201Created, new { proposal.Id, Created = true });
    }

    /// <summary>
    /// RED-04, RED-09: a draft of assisted drafting answers an open request, of the same task and on the same record.
    /// It is always created (several requesters, several drafts), carries the requester of the request, the only one
    /// to see and decide it, and finishes the request. An article draft is kept normalised.
    /// </summary>
    private async Task<IActionResult> DraftAsync(ProposalFields.Field field, object target, ProposalFields.Stamped record, string after, ProposalInput input)
    {
        if (input.RequestId is not { } requestId) return BadRequest(new { message = "A draft carries the identifier of its request (requestId)." });
        await AssistedDrafting.ExpireStaleAsync(db, await AssistedDraftingSettings.ReadAsync(db));
        var request = await db.AssistedDraftingRequests.FirstOrDefaultAsync(r => r.Id == requestId);
        if (request is null) return NotFound(new { message = "Request not found." });
        if (request.TargetType != field.TargetType || request.TargetId != record.Id
            || AssistedDraftingTasks.Targets.GetValueOrDefault(request.Task) != (field.TargetType, field.Name))
            return BadRequest(new { message = "This draft does not answer this request (task or record)." });
        if (!AssistedDraftingRequest.ActiveStatuses.Contains(request.Status))
            return Conflict(new { message = $"Request {request.Status.ToLowerInvariant()}: draft refused." });
        var reasons = input.Reasons?.Trim() ?? "";
        if (reasons.Length > 1000) return BadRequest(new { message = "Reasons: 1,000 characters at most." });

        var now = DateTime.UtcNow;
        var proposal = new Proposal
        {
            Feature = field.Feature, TargetType = field.TargetType, TargetId = record.Id, PerimeterId = record.PerimeterId, Field = field.Name,
            Before = field.Read(target), After = field.OwnRoute ? ArticleDraft.Parse(after)!.Normalized().Json() : after, Reasons = reasons,
            CitedJson = JsonSerializer.Serialize((input.Cited ?? []).Take(20).ToList(), JsonSerializerOptions.Web),
            Confidence = input.Confidence is { } c ? Math.Clamp(c, 0, 1) : null, RequestedBy = request.RequestedBy, RequestId = request.Id,
        };
        db.Proposals.Add(proposal);
        await db.SaveChangesAsync();
        request.StartedAt ??= now;
        (request.ProposalId, request.Status, request.FinishedAt, request.UpdatedAt) = (proposal.Id, AssistedDraftingRequest.Done, now, now);
        await db.SaveChangesAsync();
        return StatusCode(StatusCodes.Status201Created, new { proposal.Id, Created = true });
    }

    /// <summary>
    /// Proposal on a pair (merge, CMA-05 and CMA-06; relationship, CMA-02): a merge counts both ways, a relationship in
    /// its own direction. Rejected or corrected, it does not come back; open, it refreshes in place (reason, date);
    /// otherwise it is created, the other record cited. Several pairs stay open on the same record: a CI can have
    /// several candidate duplicates, several relationships to create.
    /// </summary>
    private async Task<IActionResult> PairAsync(string feature, ProposalFields.Field field, ProposalFields.Stamped record, string after, ProposalInput input)
    {
        var other = field.Other!(after)!.Value;
        var reasons = input.Reasons?.Trim() ?? "";
        if (reasons.Length > 1000) return BadRequest(new { message = "Reasons: 1,000 characters at most." });
        var mirror = field.Mirror?.Invoke(record.Id);
        var pair = await db.Proposals.Where(p => p.Feature == feature && p.TargetType == field.TargetType && p.Field == field.Name
            && ((p.TargetId == record.Id && p.After == after) || (mirror != null && p.TargetId == other && p.After == mirror))).OrderBy(p => p.Id).ToListAsync();
        if (pair.FirstOrDefault(p => p.Status is Proposal.Rejected or Proposal.Corrected) is { } declined)
            return Ok(new { declined.Id, Created = false });
        if (pair.FirstOrDefault(p => p.Status == Proposal.Open) is { } open)
        {
            // Stale (one of the two changed since), it becomes acceptable again: the container has just judged it again.
            var changed = ProposalFields.Stamp(await ProposalFields.LoadAsync(db, field.TargetType, other))?.UpdatedAt;
            if (open.Reasons != reasons || record.UpdatedAt > open.CreatedAt || changed > open.CreatedAt)
            {
                (open.Reasons, open.CreatedAt) = (reasons, DateTime.UtcNow);
                await db.SaveChangesAsync();
            }
            return Ok(new { open.Id, Created = false });
        }
        var proposal = new Proposal
        {
            Feature = feature, TargetType = field.TargetType, TargetId = record.Id, PerimeterId = record.PerimeterId, Field = field.Name,
            Before = null, After = after, Reasons = reasons,
            CitedJson = JsonSerializer.Serialize(new List<CitedRef> { new(field.TargetType, other) }, JsonSerializerOptions.Web),
            Confidence = input.Confidence is { } c ? Math.Clamp(c, 0, 1) : null,
        };
        db.Proposals.Add(proposal);
        await db.SaveChangesAsync();
        return StatusCode(StatusCodes.Status201Created, new { proposal.Id, Created = true });
    }
}
