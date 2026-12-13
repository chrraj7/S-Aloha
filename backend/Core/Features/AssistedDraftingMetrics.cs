using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Features;

/// <summary>
/// RED-11: measurement of assisted drafting, as pure functions. Task of a draft from its field; share of the text changed
/// on review (edit distance on words, relative to the longer of the two texts).
/// </summary>
public static class AssistedDraftingMeasure
{
    /// <summary>Measured tasks, in the order of RED-01.</summary>
    public static readonly (string Task, string Label)[] Measured = [.. AssistedDraftingTasks.Labels.Select(t => (t.Key, t.Value))];

    public static string? TaskOf(string targetType, string field) =>
        AssistedDraftingTasks.Targets.FirstOrDefault(t => t.Value == (targetType, field)).Key;

    /// <summary>Words compared at most: the distance is computed in bounded time.</summary>
    public const int MaxWords = 2000;

    private static string[] Words(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Take(MaxWords).ToArray();

    /// <summary>Share (%) of the text changed between the draft and the text kept.</summary>
    public static int ModifiedPercent(string draft, string final)
    {
        var a = Words(draft);
        var b = Words(final);
        if (a.Length == 0 && b.Length == 0) return 0;
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        var current = new int[b.Length + 1];
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
                current[j] = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            (previous, current) = (current, previous);
        }
        return (int)Math.Round(previous[b.Length] * 100.0 / Math.Max(a.Length, b.Length));
    }

    /// <summary>The text of a draft (or of its kept value): article, title, summary, content and keywords; review, the review alone.</summary>
    public static string TextOf(string task, string value)
    {
        if (task == AssistedDraftingTasks.Article)
            return ArticleDraft.Parse(value) is { } a ? string.Join("\n", a.Title, a.Summary, a.Content, a.KeywordsText) : value;
        // The kept description contains the old description, then the review under its heading (RED-09).
        var at = value.LastIndexOf(ReviewDraft.Heading, StringComparison.Ordinal);
        return at < 0 ? value : value[(at + ReviewDraft.Heading.Length)..];
    }

    /// <summary>RED-09, RED-11: identifier of the created article, kept in the kept value of an article draft.</summary>
    public static int? ArticleIdOf(string? final)
    {
        try { return final is null ? null : JsonDocument.Parse(final).RootElement.TryGetProperty("articleId", out var id) ? id.GetInt32() : null; }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { return null; }
    }

    public static int Share(int n, int total) => total == 0 ? 0 : (int)Math.Round(n * 100.0 / total);

    /// <summary>REP-70: per task, the decisions on the drafts (the managers' reporting, managed perimeters).</summary>
    public static List<object> Tasks(IEnumerable<(string TargetType, string Field, string Status)> proposals)
    {
        var tasks = proposals.Select(p => (Task: TaskOf(p.TargetType, p.Field), p.Status)).ToList();
        return Measured.Select(m =>
        {
            var d = Modules.ServiceConfigurationManagement.AssistedCmdbMetricsController.DecisionsOf(tasks.Where(t => t.Task == m.Task).Select(t => t.Status));
            return (object)new
            {
                m.Task, m.Label, Decided = d.Total, d.Accepted, d.Corrected, d.Rejected, d.Expired, d.Pending,
                d.AcceptedShare, d.CorrectedShare, d.RejectedShare, d.ExpiredShare,
            };
        }).ToList();
    }

    /// <summary>Usual length (median, in seconds) of a task's requests finished over 30 days; null without a request.</summary>
    public static int? UsualSeconds(IEnumerable<double> seconds)
    {
        var sorted = seconds.Order().ToList();
        return sorted.Count == 0 ? null : (int)Math.Round(sorted[sorted.Count / 2]);
    }

}

/// <summary>
/// RED-11: measurement of assisted drafting, per task, over 30 and 90 days. Decisions on the drafts created over the period
/// (accepted as they are, corrected with the average share of the text changed, rejected, expired; open ones wait); drafts
/// set aside by validation (form, facts absent from the sources); requests finished and failed, and their length; for
/// articles, the share published within 30 days after acceptance. Administration › Optional features › Assisted drafting.
/// </summary>
[ApiController]
[Route("api/admin/assisted-drafting/metrics")]
[Authorize(Policy = "Admin")]
[RequiresFeature(FeatureCatalog.AssistedDrafting)]
public class AssistedDraftingMetricsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var now = DateTime.UtcNow;
        var since = now.AddDays(-90);
        var ct = HttpContext.RequestAborted;
        var proposals = (await db.Proposals.AsNoTracking().Where(p => p.Feature == FeatureCatalog.AssistedDrafting && p.CreatedAt >= since)
            .Select(p => new { p.TargetType, p.Field, p.Status, p.CreatedAt, p.DecidedAt, p.After, p.FinalValue }).ToListAsync(ct))
            .Select(p => (Task: AssistedDraftingMeasure.TaskOf(p.TargetType, p.Field), p.Status, p.CreatedAt, p.DecidedAt, p.After, p.FinalValue)).ToList();
        var requests = await db.AssistedDraftingRequests.AsNoTracking().Where(r => r.RequestedAt >= since)
            .Select(r => new { r.Task, r.Status, r.RequestedAt, r.FinishedAt, r.DiscardedSchema, r.DiscardedFacts }).ToListAsync(ct);
        // RED-11: an accepted article is published within 30 days if its first published version (KB-15) is.
        var articleIds = proposals.Select(p => AssistedDraftingMeasure.ArticleIdOf(p.FinalValue)).OfType<int>().ToList();
        var firstPublished = await db.KnowledgeArticleVersions.AsNoTracking().Where(v => articleIds.Contains(v.ArticleId) && v.Version == 1)
            .ToDictionaryAsync(v => v.ArticleId, v => v.PublishedAt, ct);

        object Window(int days)
        {
            var from = now.AddDays(-days);
            return new
            {
                Days = days,
                Tasks = AssistedDraftingMeasure.Measured.Select(m =>
                {
                    var mine = proposals.Where(p => p.Task == m.Task && p.CreatedAt >= from).ToList();
                    var d = Modules.ServiceConfigurationManagement.AssistedCmdbMetricsController.DecisionsOf(mine.Select(p => p.Status));
                    var corrected = mine.Where(p => p.Status == Proposal.Corrected && p.FinalValue is not null)
                        .Select(p => AssistedDraftingMeasure.ModifiedPercent(AssistedDraftingMeasure.TextOf(m.Task, p.After),
                            AssistedDraftingMeasure.TextOf(m.Task, p.FinalValue!))).ToList();
                    var kept = mine.Where(p => p.Status is Proposal.Accepted or Proposal.Corrected).ToList();
                    var published = kept.Count(p => AssistedDraftingMeasure.ArticleIdOf(p.FinalValue) is { } id && firstPublished.TryGetValue(id, out var at)
                        && p.DecidedAt is { } decided && at - decided <= TimeSpan.FromDays(30));
                    var asked = requests.Where(r => r.Task == m.Task && r.RequestedAt >= from).ToList();
                    var durations = asked.Where(r => r.Status == AssistedDraftingRequest.Done && r.FinishedAt is not null)
                        .Select(r => (r.FinishedAt!.Value - r.RequestedAt).TotalSeconds).ToList();
                    return new
                    {
                        m.Task, m.Label, Decided = d.Total, d.Accepted, d.Corrected, d.Rejected, d.Expired, d.Pending,
                        d.AcceptedShare, d.CorrectedShare, d.RejectedShare, d.ExpiredShare,
                        ModifiedShare = corrected.Count == 0 ? 0 : (int)Math.Round(corrected.Average()),
                        DiscardedSchema = asked.Sum(r => r.DiscardedSchema), DiscardedFacts = asked.Sum(r => r.DiscardedFacts),
                        Requests = asked.Count, Done = durations.Count, Failed = asked.Count(r => r.Status == AssistedDraftingRequest.Failed),
                        AverageSeconds = durations.Count == 0 ? 0 : (int)Math.Round(durations.Average()),
                        LongestSeconds = durations.Count == 0 ? 0 : (int)Math.Round(durations.Max()),
                        // Articles only: the review is not published, it fills a description.
                        Published = m.Task == AssistedDraftingTasks.Article ? published : (int?)null,
                        PublishedShare = m.Task == AssistedDraftingTasks.Article ? AssistedDraftingMeasure.Share(published, kept.Count) : (int?)null,
                    };
                }).ToList(),
            };
        }
        return Ok(new { Windows = new[] { Window(30), Window(90) } });
    }
}
