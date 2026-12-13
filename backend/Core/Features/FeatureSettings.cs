using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Audit;
using SAloha.Api.Core.Data;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Core.Features;

/// <summary>
/// OPT-02: settings specific to a feature, kept as JSON on its row: their bounds (400 outside them) and the fields
/// traced in the audit log, label and readable value (OPT-07).
/// </summary>
public interface IFeatureSettings
{
    string? Error();
    IEnumerable<(string Label, string Value)> Traced();
}

/// <summary>
/// TRI-13: settings of assisted ticket triage, by the Admin. The bounds are those of the rule; a suggestion switched
/// off (category, service, group, impact, probable outage) is no longer proposed, neither while typing nor in the background.
/// </summary>
public record TriageSettings(int Neighbours = 10, int MinVoters = 3, int MinSharePercent = 50, int CorrelationWindowMinutes = 60,
    int OutageThreshold = 3, double CorrelationMinSimilarity = 0.60, bool SuggestCategory = true, bool SuggestService = true,
    bool SuggestGroup = true, bool SuggestImpact = true, bool SuggestOutage = true) : IFeatureSettings
{
    private static string N(int v) => v.ToString(CultureInfo.InvariantCulture);
    private static string Yes(bool v) => v ? "yes" : "no";

    /// <summary>Fields traced in the audit log (OPT-07): label and readable value.</summary>
    public static readonly (string Label, Func<TriageSettings, string> Read)[] Fields =
    [
        ("Neighbours", s => N(s.Neighbours)), ("Minimum voters", s => N(s.MinVoters)), ("Minimum share (%)", s => N(s.MinSharePercent)),
        ("Correlation window (min)", s => N(s.CorrelationWindowMinutes)), ("Probable outage threshold", s => N(s.OutageThreshold)),
        ("Similarity threshold", s => s.CorrelationMinSimilarity.ToString("0.00", CultureInfo.GetCultureInfo("en-GB"))),
        ("Suggest the category", s => Yes(s.SuggestCategory)), ("Suggest the service", s => Yes(s.SuggestService)),
        ("Suggest the group", s => Yes(s.SuggestGroup)), ("Suggest the impact", s => Yes(s.SuggestImpact)),
        ("Flag probable outages", s => Yes(s.SuggestOutage)),
    ];

    /// <summary>TRI-13: message (400) if a setting goes outside its bounds, null otherwise.</summary>
    public string? Error()
    {
        static string? Range(string label, double v, double min, double max) =>
            v < min || v > max ? $"{label}: from {min.ToString(CultureInfo.GetCultureInfo("en-GB"))} to {max.ToString(CultureInfo.GetCultureInfo("en-GB"))}." : null;
        return Range("Neighbours", Neighbours, 5, 20) ?? Range("Minimum voters", MinVoters, 2, 10)
            ?? Range("Minimum share (%)", MinSharePercent, 50, 100) ?? Range("Correlation window (min)", CorrelationWindowMinutes, 15, 240)
            ?? Range("Probable outage threshold", OutageThreshold, 2, 20) ?? Range("Similarity threshold", CorrelationMinSimilarity, 0.40, 0.95)
            ?? (MinVoters > Neighbours ? "Minimum voters: no more than neighbours." : null);
    }

    public IEnumerable<(string Label, string Value)> Traced() => Fields.Select(f => (f.Label, f.Read(this)));

    public static TriageSettings Of(OptionalFeature? row) => FeatureSettings.Read(row, () => new TriageSettings());
}

/// <summary>The features that have their own settings: their type and how they are read from the feature's row.</summary>
public static class FeatureSettings
{
    private static readonly Dictionary<string, (Type Type, Func<OptionalFeature?, IFeatureSettings> Of)> Known = new()
    {
        [FeatureCatalog.AssistedTriage] = (typeof(TriageSettings), TriageSettings.Of),
        [FeatureCatalog.AssistedCmdb] = (typeof(AssistedCmdbSettings), AssistedCmdbSettings.Of),
        [FeatureCatalog.AssistedDrafting] = (typeof(AssistedDraftingSettings), AssistedDraftingSettings.Of),
    };

    public static bool Has(string key) => Known.ContainsKey(key);

    public static IFeatureSettings Of(string key, OptionalFeature? row) => Known[key].Of(row);

    /// <summary>An input read according to the type of the feature's settings; null if it is not one.</summary>
    public static IFeatureSettings? Parse(string key, JsonElement body)
    {
        try { return body.Deserialize(Known[key].Type, JsonSerializerOptions.Web) as IFeatureSettings; }
        catch (JsonException) { return null; }
    }

    /// <summary>Saved settings; absent or unreadable: the default ones.</summary>
    public static T Read<T>(OptionalFeature? row, Func<T> defaults) where T : class
    {
        if (string.IsNullOrEmpty(row?.SettingsJson)) return defaults();
        try { return JsonSerializer.Deserialize<T>(row.SettingsJson, JsonSerializerOptions.Web) ?? defaults(); }
        catch (JsonException) { return defaults(); }
    }

    public static async Task<OptionalFeature?> RowAsync(AppDbContext db, string key, CancellationToken ct = default) =>
        await db.OptionalFeatures.AsNoTracking().FirstOrDefaultAsync(f => f.Key == key, ct);
}

/// <summary>
/// TRI-13, CMA-12, RED-13, OPT-02, OPT-07: settings specific to a feature, read and changed by the Admin; each setting
/// changed is traced in the audit log, a request that changes nothing writes nothing. Assisted triage, the assisted CMDB
/// and assisted drafting have some; another key: 404.
/// </summary>
[ApiController]
[Route("api/admin/features/{key}/settings")]
[Authorize(Policy = "Admin")]
public class FeatureSettingsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(string key) =>
        !FeatureSettings.Has(key) ? NotFound() : Ok(FeatureSettings.Of(key, await FeatureSettings.RowAsync(db, key, HttpContext.RequestAborted)));

    [HttpPut]
    public async Task<IActionResult> Put(string key, JsonElement body)
    {
        var feature = FeatureCatalog.ByKey(key);
        if (feature is null || !FeatureSettings.Has(key)) return NotFound();
        if (FeatureSettings.Parse(key, body) is not { } settings) return BadRequest(new { message = "Unreadable settings." });
        if (settings.Error() is { } error) return BadRequest(new { message = error });
        if (settings is AssistedCmdbSettings cmdb) settings = cmdb.Normalized();
        if (settings is AssistedDraftingSettings drafting) settings = drafting.Normalized();
        var ct = HttpContext.RequestAborted;
        var row = await db.OptionalFeatures.FirstOrDefaultAsync(f => f.Key == key, ct);
        var before = FeatureSettings.Of(key, row).Traced().ToDictionary(f => f.Label, f => f.Value);
        var changed = settings.Traced().Where(f => before.GetValueOrDefault(f.Label) != f.Value).ToList();
        if (changed.Count == 0) return Ok(settings);

        if (row is null) db.OptionalFeatures.Add(row = new OptionalFeature { Key = key });
        var me = User.Identity?.Name ?? "";
        var display = User.FindFirst("displayName")?.Value ?? me;
        foreach (var (label, value) in changed)
            db.AuditEntries.Add(new AuditEntry
            {
                EntityType = FeaturesController.AuditType, EntityId = Array.IndexOf(FeatureCatalog.All, feature) + 1,
                Reference = FeaturesController.AuditReference, Action = AuditEntry.Modification, Field = $"{feature.Name} — {label}",
                OldValue = before.GetValueOrDefault(label), NewValue = value, Author = me, AuthorDisplayName = display, At = DateTime.UtcNow,
            });
        row.SettingsJson = JsonSerializer.Serialize(settings, settings.GetType(), JsonSerializerOptions.Web);
        (row.UpdatedAt, row.UpdatedBy) = (DateTime.UtcNow, display);
        await db.SaveChangesAsync(ct);
        return Ok(settings);
    }
}

/// <summary>TRI-13, CMA-12: the container reads the settings of an enabled feature (403 otherwise, OPT-04) on the internal port.</summary>
[ApiController]
[Route("internal/features/{key}/settings")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
public class InternalFeatureSettingsController(AppDbContext db, IFeatureGate gate) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(string key)
    {
        if (FeatureCatalog.ByKey(key) is null || !await gate.IsEnabledAsync(key, HttpContext.RequestAborted)) return StatusCode(StatusCodes.Status403Forbidden);
        if (!FeatureSettings.Has(key)) return NotFound();
        return Ok(FeatureSettings.Of(key, await FeatureSettings.RowAsync(db, key, HttpContext.RequestAborted)));
    }
}
