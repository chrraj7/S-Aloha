using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Modules.ServiceConfigurationManagement;

/// <summary>
/// CMA-01: an assisted CMDB analysis, launched by a manager on a whole perimeter or on a selection of CIs,
/// with its tasks (CMA-02). Only one at a time per perimeter (unique index filtered on the active analyses); Queued,
/// then In progress, Finished or Failed, reason kept (OPT-28). The <c>features</c> container receives it through the
/// event stream and reports on it through the internal port.
/// </summary>
public class AssistedCmdbAnalysis : IHasPerimeter
{
    public const string Queued = "Queued", Running = "In progress", Done = "Done", Failed = "Failed";
    public static readonly string[] Statuses = [Queued, Running, Done, Failed];
    public static readonly string[] ActiveStatuses = [Queued, Running];

    public int Id { get; set; }
    public int PerimeterId { get; set; }
    /// <summary>Chosen tasks (keys of <see cref="AssistedCmdbTasks"/>), separated by commas.</summary>
    [MaxLength(100)] public string Tasks { get; set; } = "";
    /// <summary>Chosen CIs, separated by commas; null: the whole perimeter (retired CIs excluded).</summary>
    public string? ItemIds { get; set; }
    [MaxLength(20)] public string Status { get; set; } = Queued;
    [MaxLength(500)] public string? Reason { get; set; }
    /// <summary>CIs analysed: the selection, or the CIs of the perimeter at launch.</summary>
    public int ItemCount { get; set; }
    public int ProposalCount { get; set; }
    /// <summary>CMA-09: proposals set aside (non-compliant).</summary>
    public int RejectedCount { get; set; }
    [MaxLength(200)] public string RequestedBy { get; set; } = "";
    [MaxLength(200)] public string RequestedByDisplayName { get; set; } = "";
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    /// <summary>Last report of the container; with no news for <c>AssistedCmdb:StaleMinutes</c>, the analysis is interrupted.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<string> TaskList => Tasks.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
    public List<int>? ItemList => ItemIds?.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
}

/// <summary>CMA-02: the tasks of an analysis, key and label.</summary>
public static class AssistedCmdbTasks
{
    public const string Rename = "rename", Normalize = "normalize", Reclassify = "reclassify", Merge = "merge", Relate = "relate",
        Criticality = "criticality";

    public static readonly Dictionary<string, string> Labels = new()
    {
        [Rename] = "Rename", [Normalize] = "Normalise", [Reclassify] = "Reclassify", [Merge] = "Merge", [Relate] = "Link",
        [Criticality] = "Criticality",
    };
}

/// <summary>
/// CMA-12: settings of the assisted CMDB, by the Admin (OPT-02): tasks offered to managers, CIs at most per
/// analysis (from 20 to 500; <c>AssistedCmdb:MaxItems</c> stays the operator's ceiling), pairs at most per Merge
/// request (from 10 to 50, CMA-06), staging help (CMA-08). A removed task is no longer launched, nor handled by the container.
/// </summary>
public record AssistedCmdbSettings : IFeatureSettings
{
    public const int MinItems = 20, MaxItemsCeiling = 500, MinPairs = 10, MaxPairs = 50;

    /// <summary>CMA-11: by default, the tasks measured at 70 % precision at least (Normalise, Merge, Relate switched off).</summary>
    public static readonly string[] DefaultTasks = [AssistedCmdbTasks.Rename, AssistedCmdbTasks.Reclassify, AssistedCmdbTasks.Criticality];

    public string[] Tasks { get; init; } = [.. DefaultTasks];
    public int MaxItems { get; init; } = MaxItemsCeiling;
    public int PairsPerRequest { get; init; } = MaxPairs;
    public bool StagingHelp { get; init; } = true;

    public string? Error()
    {
        if (Tasks is null) return "Proposed tasks: a list is expected.";
        if (Tasks.FirstOrDefault(t => !AssistedCmdbTasks.Labels.ContainsKey(t ?? "")) is { } unknown)
            return $"Unknown task: “{unknown}”. Values: {string.Join(", ", AssistedCmdbTasks.Labels.Keys)}.";
        if (MaxItems is < MinItems or > MaxItemsCeiling) return $"CIs at most per analysis: from {MinItems} to {MaxItemsCeiling}.";
        if (PairsPerRequest is < MinPairs or > MaxPairs) return $"Pairs at most per request: from {MinPairs} to {MaxPairs}.";
        return null;
    }

    /// <summary>The tasks without duplicates, in the order of the list (CMA-02).</summary>
    public AssistedCmdbSettings Normalized() => this with { Tasks = [.. AssistedCmdbTasks.Labels.Keys.Where(Tasks.Contains)] };

    public IEnumerable<(string Label, string Value)> Traced()
    {
        var tasks = Normalized().Tasks;
        yield return ("Proposed tasks", tasks.Length == 0 ? "none" : string.Join(", ", tasks.Select(t => AssistedCmdbTasks.Labels[t])));
        yield return ("CIs at most per analysis", MaxItems.ToString(CultureInfo.InvariantCulture));
        yield return ("Pairs at most per request", PairsPerRequest.ToString(CultureInfo.InvariantCulture));
        yield return ("Staging area help", StagingHelp ? "yes" : "no");
    }

    public static AssistedCmdbSettings Of(OptionalFeature? row) => FeatureSettings.Read(row, () => new AssistedCmdbSettings());

    public static async Task<AssistedCmdbSettings> ReadAsync(AppDbContext db, CancellationToken ct = default) =>
        Of(await FeatureSettings.RowAsync(db, FeatureCatalog.AssistedCmdb, ct));
}

/// <summary>Launch: perimeter, tasks, and chosen CIs (absent: the whole perimeter).</summary>
public record AnalysisInput(int? PerimeterId, string[]? Tasks, int[]? ConfigurationItemIds);

public record AssistedCmdbAnalysisView(int Id, int PerimeterId, string PerimeterName, List<string> Tasks, bool WholePerimeter, int ItemCount,
    string Status, string? Reason, int ProposalCount, int RejectedCount, string RequestedBy, DateTime RequestedAt, DateTime? StartedAt,
    DateTime? FinishedAt)
{
    public static AssistedCmdbAnalysisView From(AssistedCmdbAnalysis a, string perimeter) => new(a.Id, a.PerimeterId, perimeter, a.TaskList,
        a.ItemIds is null, a.ItemCount, a.Status, a.Reason, a.ProposalCount, a.RejectedCount, a.RequestedByDisplayName, a.RequestedAt, a.StartedAt,
        a.FinishedAt);
}

/// <summary>
/// Configuration › Assisted CMDB: launching and following the analyses (CMA-01), managers of the perimeter. With the
/// assisted CMDB switched off, the routes do not exist (OPT-04).
/// </summary>
[ApiController]
[Route("api/assisted-cmdb/analyses")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedCmdb)]
public class AssistedCmdbAnalysesController(AppDbContext db, PerimeterAccess access, IConfiguration config) : ControllerBase
{
    /// <summary>CMA-01, CMA-12: the Admin's setting, under the operator's ceiling.</summary>
    private int MaxItems(AssistedCmdbSettings settings) => Math.Max(1, Math.Min(config.GetValue("AssistedCmdb:MaxItems", 500), settings.MaxItems));
    private int StaleMinutes => Math.Max(1, config.GetValue("AssistedCmdb:StaleMinutes", 30));

    private async Task<Dictionary<int, string>> PerimeterNamesAsync() =>
        await db.Perimeters.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Name);

    /// <summary>CMA-12: what the Admin has set and the interface needs: tasks offered, CIs at most, staging help.</summary>
    [HttpGet("~/api/assisted-cmdb/settings")]
    public async Task<IActionResult> Settings()
    {
        var settings = await AssistedCmdbSettings.ReadAsync(db, HttpContext.RequestAborted);
        return Ok(new { settings.Normalized().Tasks, MaxItems = MaxItems(settings), settings.StagingHelp });
    }

    [HttpPost]
    public async Task<IActionResult> Launch(AnalysisInput input)
    {
        var (perimeter, error, forbidden) = await access.ChooseAsync(input.PerimeterId);
        if (forbidden) return Forbid();
        if (error is not null) return BadRequest(new { message = error });
        var scope = await access.GetAsync();
        if (!scope.ManagerOn(perimeter!.Value)) return Forbid();

        var tasks = (input.Tasks ?? []).Select(t => t?.Trim() ?? "").Distinct().ToList();
        if (tasks.Count == 0) return BadRequest(new { message = "Choose at least one task." });
        if (tasks.FirstOrDefault(t => !AssistedCmdbTasks.Labels.ContainsKey(t)) is { } unknown)
            return BadRequest(new { message = $"Unknown task: “{unknown}”. Values: {string.Join(", ", AssistedCmdbTasks.Labels.Keys)}." });
        // CMA-12: a task the Admin does not offer is not launched.
        var settings = await AssistedCmdbSettings.ReadAsync(db);
        if (tasks.FirstOrDefault(t => !settings.Tasks.Contains(t)) is { } cut)
            return BadRequest(new { message = $"Task not proposed by the administrator: “{AssistedCmdbTasks.Labels[cut]}”." });
        var maxItems = MaxItems(settings);

        int count;
        string? itemIds = null;
        if (input.ConfigurationItemIds is { } chosen)
        {
            var ids = chosen.Distinct().ToList();
            if (ids.Count == 0) return BadRequest(new { message = "Choose at least one CI, or the whole perimeter." });
            if (ids.Count > maxItems) return BadRequest(new { message = $"{maxItems} CIs at most per analysis." });
            var found = await db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id) && c.PerimeterId == perimeter)
                .Select(c => c.Id).ToListAsync();
            if (found.Count != ids.Count) return BadRequest(new { message = "CIs not found or outside the analysis perimeter." });
            (count, itemIds) = (ids.Count, string.Join(',', ids.Order()));
        }
        else
        {
            count = await db.ConfigurationItems.CountAsync(c => c.PerimeterId == perimeter && c.Status != "Retired");
            if (count == 0) return BadRequest(new { message = "No CI to analyse in this perimeter." });
            if (count > maxItems)
                return BadRequest(new { message = $"The perimeter has {count} CIs: choose {maxItems} at most." });
        }

        // Without a report from the container for too long, an active analysis is interrupted and no longer blocks.
        var stale = DateTime.UtcNow.AddMinutes(-StaleMinutes);
        foreach (var old in await db.AssistedCmdbAnalyses.Where(a => a.PerimeterId == perimeter
                     && AssistedCmdbAnalysis.ActiveStatuses.Contains(a.Status) && a.UpdatedAt < stale).ToListAsync())
            (old.Status, old.Reason, old.FinishedAt, old.UpdatedAt) =
                (AssistedCmdbAnalysis.Failed, $"Interrupted: no report from the container for {StaleMinutes} minutes.", DateTime.UtcNow, DateTime.UtcNow);
        await db.SaveChangesAsync();
        if (await db.AssistedCmdbAnalyses.AsNoTracking().FirstOrDefaultAsync(a => a.PerimeterId == perimeter
                && AssistedCmdbAnalysis.ActiveStatuses.Contains(a.Status)) is { } running)
            return Conflict(new { message = $"An analysis is already {running.Status.ToLowerInvariant()} on this perimeter (no. {running.Id})." });

        var analysis = new AssistedCmdbAnalysis
        {
            PerimeterId = perimeter.Value, Tasks = string.Join(',', tasks), ItemIds = itemIds, ItemCount = count,
            RequestedBy = User.Identity?.Name ?? "", RequestedByDisplayName = User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "",
        };
        db.AssistedCmdbAnalyses.Add(analysis);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two simultaneous launches: the unique index of the active analyses keeps only one.
            return Conflict(new { message = "An analysis has just been started on this perimeter." });
        }
        var names = await PerimeterNamesAsync();
        return Accepted(AssistedCmdbAnalysisView.From(analysis, names.GetValueOrDefault(analysis.PerimeterId, "")));
    }

    /// <summary>Analyses of the perimeters the user manages, newest first (50).</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? perimeter)
    {
        var scope = await access.GetAsync();
        if (perimeter is { } p && !scope.ManagerOn(p)) return Forbid();
        var query = db.AssistedCmdbAnalyses.AsNoTracking();
        if (perimeter is not null) query = query.Where(a => a.PerimeterId == perimeter);
        else if (!scope.Global)
        {
            var managed = scope.ManagedIds.ToList();
            query = query.Where(a => managed.Contains(a.PerimeterId));
        }
        var items = await query.OrderByDescending(a => a.Id).Take(50).ToListAsync();
        var names = await PerimeterNamesAsync();
        return Ok(items.Select(a => AssistedCmdbAnalysisView.From(a, names.GetValueOrDefault(a.PerimeterId, ""))));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var a = await db.AssistedCmdbAnalyses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (a is null || !(await access.GetAsync()).ManagerOn(a.PerimeterId)) return NotFound();
        var names = await PerimeterNamesAsync();
        return Ok(AssistedCmdbAnalysisView.From(a, names.GetValueOrDefault(a.PerimeterId, "")));
    }
}

/// <summary>Report of the container: new state, reason for a failure, proposals made and set aside so far.</summary>
public record AnalysisReport(string? Status, string? Reason, int? ProposalCount, int? RejectedCount);

/// <summary>
/// CMA-01: the container reads the analysis announced by the stream (<c>analysis.requested</c>) and reports on it: In
/// progress at the start then after each batch (the last report keeps it alive), Finished or Failed at the end. A
/// finished analysis no longer changes (409); nor does going backwards.
/// </summary>
[ApiController]
[Route("internal/assisted-cmdb/analyses")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedCmdb)]
public class InternalAssistedCmdbAnalysesController(AppDbContext db) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var a = await db.AssistedCmdbAnalyses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return NotFound();
        return Ok(new { a.Id, a.PerimeterId, Tasks = a.TaskList, ConfigurationItemIds = a.ItemList, a.Status, a.ItemCount });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Report(int id, AnalysisReport report)
    {
        var a = await db.AssistedCmdbAnalyses.FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return NotFound();
        var next = report.Status ?? a.Status;
        if (!AssistedCmdbAnalysis.Statuses.Contains(next))
            return BadRequest(new { message = $"Unknown status: “{next}”. Values: {string.Join(", ", AssistedCmdbAnalysis.Statuses)}." });
        var allowed = a.Status switch
        {
            AssistedCmdbAnalysis.Queued => next is AssistedCmdbAnalysis.Running or AssistedCmdbAnalysis.Failed,
            AssistedCmdbAnalysis.Running => next is AssistedCmdbAnalysis.Running or AssistedCmdbAnalysis.Done or AssistedCmdbAnalysis.Failed,
            _ => false,
        };
        if (!allowed) return Conflict(new { message = $"Analysis {a.Status.ToLowerInvariant()}: move to “{next}” refused." });
        if (next == AssistedCmdbAnalysis.Failed && string.IsNullOrWhiteSpace(report.Reason))
            return BadRequest(new { message = "A failed analysis carries its reason (OPT-28)." });
        if ((report.Reason?.Length ?? 0) > 500 || report.ProposalCount < 0 || report.RejectedCount < 0)
            return BadRequest(new { message = "Reason of 500 characters at most; positive counts." });

        var now = DateTime.UtcNow;
        if (a.Status == AssistedCmdbAnalysis.Queued && next != AssistedCmdbAnalysis.Queued) a.StartedAt ??= now;
        if (next is AssistedCmdbAnalysis.Done or AssistedCmdbAnalysis.Failed) a.FinishedAt = now;
        (a.Status, a.UpdatedAt) = (next, now);
        if (report.Reason is not null) a.Reason = report.Reason.Trim();
        if (report.ProposalCount is { } proposals) a.ProposalCount = proposals;
        if (report.RejectedCount is { } rejected) a.RejectedCount = rejected;
        await db.SaveChangesAsync();
        return Ok(new { a.Id, a.Status });
    }
}

/// <summary>
/// CMA-04: naming convention of a CI type, kept by the managers in Settings: a description and examples, passed to
/// the model. Without a convention for a type, the Rename task does not apply to it.
/// </summary>
public class NamingConvention
{
    public const int MaxExamples = 5, MaxExampleLength = 100, MaxDescriptionLength = 500;

    public int Id { get; set; }
    [MaxLength(30)] public string CiType { get; set; } = "";
    [MaxLength(500)] public string Description { get; set; } = "";
    /// <summary>Examples, one per line.</summary>
    [MaxLength(600)] public string Examples { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(200)] public string UpdatedBy { get; set; } = "";

    public List<string> ExampleList => Examples.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
}

/// <summary>Input of a convention; an empty description removes it.</summary>
public record NamingInput(string? Description, string[]? Examples);

public record NamingConventionView(string CiType, string Description, List<string> Examples, DateTime UpdatedAt, string UpdatedBy)
{
    public static NamingConventionView From(NamingConvention n) => new(n.CiType, n.Description, n.ExampleList, n.UpdatedAt, n.UpdatedBy);
}

/// <summary>
/// Settings › Naming convention (CMA-04): read by everyone, written by a manager of at least one perimeter (PER-13,
/// like the other reference data without a perimeter). With the assisted CMDB switched off, the routes do not exist.
/// </summary>
[ApiController]
[Route("api/assisted-cmdb/naming")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedCmdb)]
public class AssistedCmdbNamingController(AppDbContext db) : ControllerBase
{
    internal static async Task<List<NamingConvention>> AllAsync(AppDbContext db) =>
        (await db.NamingConventions.AsNoTracking().ToListAsync()).OrderBy(n => Array.IndexOf(ConfigurationItem.Types, n.CiType)).ToList();

    [HttpGet]
    public async Task<IActionResult> List() => Ok((await AllAsync(db)).Select(NamingConventionView.From));

    [HttpPut("{ciType}")]
    [Authorize(Policy = "Manager")]
    public async Task<IActionResult> Put(string ciType, NamingInput input)
    {
        if (!ConfigurationItem.Types.Contains(ciType))
            return BadRequest(new { message = $"Unknown CI type: “{ciType}”. Values: {string.Join(", ", ConfigurationItem.Types)}." });
        var description = input.Description?.Trim() ?? "";
        var examples = (input.Examples ?? []).Select(e => e?.Trim() ?? "").Where(e => e != "").Distinct().ToList();
        if (description.Length > NamingConvention.MaxDescriptionLength)
            return BadRequest(new { message = $"Description: {NamingConvention.MaxDescriptionLength} characters at most." });
        if (examples.Count > NamingConvention.MaxExamples || examples.Any(e => e.Length > NamingConvention.MaxExampleLength || e.Contains('\n')))
            return BadRequest(new { message = $"{NamingConvention.MaxExamples} examples at most, each one line of {NamingConvention.MaxExampleLength} characters at most." });

        var n = await db.NamingConventions.FirstOrDefaultAsync(x => x.CiType == ciType);
        if (description == "")
        {
            // Without a description, no more convention: Rename no longer applies to this type.
            if (n is not null) db.NamingConventions.Remove(n);
            await db.SaveChangesAsync();
            return NoContent();
        }
        if (n is null) db.NamingConventions.Add(n = new NamingConvention { CiType = ciType });
        (n.Description, n.Examples, n.UpdatedAt, n.UpdatedBy) =
            (description, string.Join('\n', examples), DateTime.UtcNow, User.FindFirst("displayName")?.Value ?? User.Identity?.Name ?? "");
        await db.SaveChangesAsync();
        return Ok(NamingConventionView.From(n));
    }
}

/// <summary>CMA-04: the container reads the conventions before an analysis that renames.</summary>
[ApiController]
[Route("internal/assisted-cmdb/naming")]
[Authorize(Policy = ContainerTokenHandler.Policy)]
[InternalFeature(FeatureCatalog.AssistedCmdb)]
public class InternalAssistedCmdbNamingController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok((await AssistedCmdbNamingController.AllAsync(db)).Select(n => new { n.CiType, n.Description, Examples = n.ExampleList }));
}

/// <summary>A CI cited by a proposal: the second one of a merge (CMA-05), the target of a relationship (CMA-02).</summary>
public record CmdbCiRef(int Id, string Reference, string Title);

/// <summary>
/// An open proposal of the queue: its CI, its task, the before and after, its reason; stale if the CI has changed since.
/// A merge also names the other CI (<c>other</c>), which the proposal suggests keeping, a relationship its target CI;
/// they are stale if one of the two has changed.
/// </summary>
public record CmdbProposalView(int Id, int CiId, string CiReference, string CiTitle, int PerimeterId, string Task, string Field, string? Before,
    string After, string Reasons, DateTime CreatedAt, bool Stale, CmdbCiRef? Other = null);

/// <summary>
/// Configuration › Assisted CMDB, proposal queue (CMA-03): the open assisted CMDB proposals on the CIs of the
/// perimeters the user manages, filtered by perimeter and by task, oldest first (200). The decision goes through
/// the common proposal routes (OPT-15), all the CI rules included.
/// </summary>
[ApiController]
[Route("api/assisted-cmdb/proposals")]
[Authorize(Policy = "User")]
[RequiresFeature(FeatureCatalog.AssistedCmdb)]
public class AssistedCmdbProposalsController(AppDbContext db, PerimeterAccess access) : ControllerBase
{
    /// <summary>Task of a proposal, from its field (CMA-02).</summary>
    public static readonly Dictionary<string, string> TaskOfField = new()
    {
        ["title"] = AssistedCmdbTasks.Rename, ["operatingSystem"] = AssistedCmdbTasks.Normalize, ["vendor"] = AssistedCmdbTasks.Normalize,
        ["model"] = AssistedCmdbTasks.Normalize, ["ciType"] = AssistedCmdbTasks.Reclassify, ["criticality"] = AssistedCmdbTasks.Criticality,
        [ProposalFields.Merge] = AssistedCmdbTasks.Merge, [ProposalFields.Relation] = AssistedCmdbTasks.Relate,
    };

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? perimeter, [FromQuery] string? task)
    {
        var scope = await access.GetAsync();
        if (perimeter is { } p && !scope.ManagerOn(p)) return Forbid();
        if (task is not null && !AssistedCmdbTasks.Labels.ContainsKey(task))
            return BadRequest(new { message = $"Unknown task: “{task}”. Values: {string.Join(", ", AssistedCmdbTasks.Labels.Keys)}." });
        var query = db.Proposals.AsNoTracking().Where(x => x.Feature == FeatureCatalog.AssistedCmdb && x.TargetType == "ci" && x.Status == Proposal.Open);
        if (perimeter is not null) query = query.Where(x => x.PerimeterId == perimeter);
        else if (!scope.Global)
        {
            var managed = scope.ManagedIds.ToList();
            query = query.Where(x => managed.Contains(x.PerimeterId));
        }
        if (task is not null)
        {
            var fields = TaskOfField.Where(f => f.Value == task).Select(f => f.Key).ToList();
            query = query.Where(x => fields.Contains(x.Field));
        }
        var proposals = await query.OrderBy(x => x.Id).Take(200).ToListAsync();
        int? OtherOf(Proposal x) => ProposalFields.Of("ci", x.Field)?.Other?.Invoke(x.After);
        var ids = proposals.Select(x => x.TargetId).Concat(proposals.Select(OtherOf).OfType<int>()).Distinct().ToList();
        var cis = await db.ConfigurationItems.AsNoTracking().Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Reference, c.Title, c.UpdatedAt, c.PerimeterId }).ToDictionaryAsync(c => c.Id);
        // The other CI of a merge or a relationship is only described if it is visible (PER-08): otherwise, refused, it waits for its rejection.
        var other = (Proposal x) => OtherOf(x) is { } o && cis.TryGetValue(o, out var c) && scope.Sees(c.PerimeterId) ? c : null;
        return Ok(proposals.Where(x => cis.ContainsKey(x.TargetId)).Select(x => new CmdbProposalView(x.Id, x.TargetId, cis[x.TargetId].Reference,
            cis[x.TargetId].Title, x.PerimeterId, TaskOfField.GetValueOrDefault(x.Field, ""), x.Field, x.Before, x.After, x.Reasons, x.CreatedAt,
            cis[x.TargetId].UpdatedAt > x.CreatedAt || other(x)?.UpdatedAt > x.CreatedAt,
            other(x) is { } c ? new CmdbCiRef(c.Id, c.Reference, c.Title) : null)));
    }
}
