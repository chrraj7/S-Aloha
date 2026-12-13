using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Features;

/// <summary>
/// Optional features (OPT-01 to OPT-08, ADR-0023): the list of enabled features, which the interface reads to show
/// only what exists, and their enabling by the Admin.
/// </summary>
[ApiController]
[Route("api")]
public class FeaturesController(AppDbContext db, FeatureStatus status, ContainerProbe probe, IFeatureGate gate) : ControllerBase
{
    public const string AuditType = "setting", AuditReference = "Features";

    /// <summary>OPT-04: the keys of the enabled features, and nothing else.</summary>
    [HttpGet("features")]
    [Authorize(Policy = "User")]
    public async Task<IEnumerable<string>> Enabled() => (await gate.EnabledAsync(HttpContext.RequestAborted)).Order();

    /// <summary>OPT-01, OPT-02: each feature, its container, its dependencies, the Admin's choice.</summary>
    [HttpGet("admin/features")]
    [Authorize(Policy = "Admin")]
    public async Task<List<FeatureView>> List() => await status.ViewsAsync(HttpContext.RequestAborted);

    /// <summary>OPT-03, OPT-07: enabling (container and dependencies checked) or switching off, traced in the audit log.</summary>
    [HttpPut("admin/features/{key}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Switch(string key, FeatureSwitchDto dto)
    {
        var feature = FeatureCatalog.ByKey(key);
        if (feature is null) return NotFound();
        var ct = HttpContext.RequestAborted;
        var warnings = new List<string>();
        if (dto.Enabled)
        {
            var container = await probe.ProbeAsync(feature.Container, ct);
            var dependencies = await status.DependenciesAsync(feature, ct);
            if (FeatureStatus.ActivationRefusal(feature, container, dependencies) is { } refusal) return BadRequest(new { message = refusal });
            warnings.AddRange(dependencies.Where(d => !d.Required && !d.Ok).Select(d => $"{d.Name}: {d.Message}"));
        }

        var row = await db.OptionalFeatures.FirstOrDefaultAsync(f => f.Key == key, ct);
        if ((row?.Enabled ?? false) != dto.Enabled)
        {
            if (row is null) db.OptionalFeatures.Add(row = new OptionalFeature { Key = key });
            var me = User.Identity?.Name ?? "";
            var display = User.FindFirst("displayName")?.Value ?? me;
            // OPT-07: the audit reference fits in 20 characters; the field names the feature.
            db.AuditEntries.Add(new AuditEntry
            {
                EntityType = AuditType, EntityId = Array.IndexOf(FeatureCatalog.All, feature) + 1, Reference = AuditReference,
                Action = AuditEntry.Modification, Field = feature.Name,
                OldValue = row.Enabled ? "switched on" : "switched off", NewValue = dto.Enabled ? "switched on" : "switched off",
                Author = me, AuthorDisplayName = display, At = DateTime.UtcNow
            });
            (row.Enabled, row.UpdatedAt, row.UpdatedBy) = (dto.Enabled, DateTime.UtcNow, display);
            await db.SaveChangesAsync(ct);
            gate.Invalidate();
        }
        var view = (await status.ViewsAsync(ct)).Single(v => v.Key == key);
        return Ok(new { Feature = view, Warnings = warnings });
    }
}
