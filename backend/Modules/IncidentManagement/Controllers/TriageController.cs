using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.IncidentManagement;

/// <summary>Incident being typed, as the form knows it (TRI-02).</summary>
public record TriageDraft(string? Title, string? Description, int? ServiceId, int[]? ConfigurationItemIds, string? Category, string? Impact,
    string? OwnerType, string? OwnerId);

/// <summary>Response of the container: suggestions and close open incidents, before the visibility filter.</summary>
public record ContainerSuggestion(string Field, string Value, string Reasons, List<CitedRef>? Cited, double? Confidence);
public record ContainerDraftSuggestions(List<ContainerSuggestion>? Suggestions, List<int>? Related);

/// <summary>
/// TRI-02: suggestions while an incident is typed, relayed to the <c>features</c> container (OPT-16: 2 seconds at
/// most; failure, timeout or missing container: empty response). TRI-11: the container looks in the perimeters
/// visible to the agent, and the response only cites what they see. With triage switched off, the route does not exist (OPT-04).
/// </summary>
[ApiController]
[Route("api/triage")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedTriage)]
public class TriageController(AppDbContext db, PerimeterAccess access, FeaturesClient features) : ControllerBase
{
    [HttpPost("suggest")]
    public async Task<IActionResult> Suggest(TriageDraft draft)
    {
        var empty = new { Suggestions = Array.Empty<object>(), Related = Array.Empty<object>() };
        if ((draft.Title?.Trim().Length ?? 0) < 4) return Ok(empty);
        var scope = await access.GetAsync();
        var perimeters = scope.Global ? await db.Perimeters.AsNoTracking().Select(p => p.Id).ToListAsync() : scope.Ids.ToList();
        if (perimeters.Count == 0) return Ok(empty);
        var answer = await features.PostAsync<ContainerDraftSuggestions>(FeatureCatalog.AssistedTriage, "/triage/suggest",
            new
            {
                draft.Title, draft.Description, draft.ServiceId, draft.ConfigurationItemIds, draft.Category, draft.Impact, draft.OwnerType, draft.OwnerId,
                Perimeters = perimeters
            }, HttpContext.RequestAborted);
        if (answer is null) return Ok(empty);

        // Sources cited and close incidents: only what the agent sees (TRI-11, PER-05).
        var wanted = (answer.Suggestions ?? []).SelectMany(s => s.Cited ?? []).Concat((answer.Related ?? []).Select(id => new CitedRef("incident", id)))
            .Distinct().ToList();
        var seen = new Dictionary<(string, int), LinkTarget>();
        foreach (var group in wanted.GroupBy(c => c.Type))
        {
            var kind = ItemLinks.ByType(group.Key);
            if (kind is null) continue;
            var ids = group.Select(c => c.Id).ToList();
            foreach (var t in await kind.Query(db).Where(t => ids.Contains(t.Id)).ToListAsync())
                if (scope.Sees(t)) seen[(group.Key, t.Id)] = t;
        }
        var services = await db.Services.AsNoTracking().Select(s => new { s.Id, s.Title }).ToDictionaryAsync(s => s.Id, s => s.Title);
        return Ok(new
        {
            Suggestions = (answer.Suggestions ?? []).Select(s => new
            {
                s.Field, s.Value,
                // Label of the value: the name of the service rather than its identifier.
                Label = s.Field == "serviceId" && int.TryParse(s.Value, out var sid) ? services.GetValueOrDefault(sid, s.Value) : s.Value,
                s.Reasons,
                Cited = (s.Cited ?? []).Where(c => seen.ContainsKey((c.Type, c.Id)))
                    .Select(c => new CitedView(c.Type, c.Id, seen[(c.Type, c.Id)].Reference, seen[(c.Type, c.Id)].Title)).ToList(),
            }).ToList(),
            Related = (answer.Related ?? []).Where(id => seen.ContainsKey(("incident", id)))
                .Select(id => new { Id = id, seen[("incident", id)].Reference, seen[("incident", id)].Title, seen[("incident", id)].Status }).ToList(),
        });
    }

    /// <summary>
    /// TRI-10: for each field, over 30 and 90 days, the share of suggestions accepted, corrected (other value
    /// kept), rejected and left (expired, or without a decision when the incident has left "New"); those of an
    /// incident still New wait for their decision and do not count yet. Suggestions applied while typing count
    /// as accepted (TRI-09). The whole installation: managers read theirs in reporting (TRI-15, REP-70).
    /// </summary>
    [HttpGet("~/api/admin/triage/metrics")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Metrics()
    {
        var now = DateTime.UtcNow;
        var rows = await db.Proposals.AsNoTracking()
            .Where(p => p.Feature == FeatureCatalog.AssistedTriage && p.TargetType == "incident" && p.CreatedAt >= now.AddDays(-90))
            .Select(p => new TriageMeasure.Row(p.Field, p.Status, p.TargetId, p.CreatedAt)).ToListAsync();
        var stillNew = await TriageMeasure.StillNewAsync(db, rows);
        object Window(int days) => new { Days = days, Fields = TriageMeasure.Fields(rows.Where(r => r.CreatedAt >= now.AddDays(-days)), stillNew) };
        return Ok(new { Windows = new[] { Window(30), Window(90) } });
    }
}
