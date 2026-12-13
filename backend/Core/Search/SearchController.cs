using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Links;
using SAloha.Api.Core.Perimeters;

namespace SAloha.Api.Core.Search;

/// <summary>
/// Hybrid search in validated content (RAG-xx, docs/reference/practices/search.md; ADR-0013).
/// </summary>
[ApiController]
[Route("api/search")]
[Authorize(Policy = "User")]
public class SearchController(AppDbContext db, HybridSearch search, IEmbeddingClient embeddings, IndexQueue queue,
    PerimeterAccess access) : ControllerBase
{
    /// <summary>
    /// RAG-13, PER-09: perimeters visible to the user (null: all, Admin), filtered in the search queries, before the
    /// ranking.
    /// </summary>
    private async Task<IReadOnlyCollection<int>?> PerimetersAsync()
    {
        var scope = await access.GetAsync();
        return scope.Global ? null : scope.Ids;
    }

    private static IReadOnlyCollection<string> TypesOf(string? types) =>
        string.IsNullOrWhiteSpace(types)
            ? SearchSources.Types
            : types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(SearchSources.Types.Contains).ToList();

    /// <summary>Free search (RAG-05): published articles, known errors and resolved problems, resolved incidents.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery] string? types, [FromQuery] int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(q)) return Ok(Array.Empty<object>());
        var max = Math.Clamp(limit, 1, 50);
        return Ok(await search.SearchAsync(q.Trim(), TypesOf(types), await PerimetersAsync(), null, max));
    }

    /// <summary>
    /// Similar cases to a record (RAG-06): its title and description serve as the query; it is excluded from the results.
    /// </summary>
    [HttpGet("similar")]
    public async Task<IActionResult> Similar([FromQuery] string type, [FromQuery] int id, [FromQuery] string? types, [FromQuery] int limit = 5)
    {
        var doc = await SearchSources.LoadAsync(db, type, id);
        var kind = ItemLinks.ByType(type);
        var source = kind is null ? null : await kind.Query(db).FirstOrDefaultAsync(t => t.Id == id);
        if (doc is null || source is null || !(await access.GetAsync()).Sees(source)) return NotFound();
        var query = doc.Title + "\n" + (doc.Text.Length > 2000 ? doc.Text[..2000] : doc.Text);
        var max = Math.Clamp(limit, 1, 20);
        return Ok(await search.SearchAsync(query, TypesOf(types), await PerimetersAsync(), (type, id), max, lexicalQuery: doc.Title));
    }

    /// <summary>State of the index and of the embeddings service (RAG-08, Admin).</summary>
    [HttpGet("status")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Status()
    {
        var byType = await db.SearchPassages.AsNoTracking().GroupBy(p => p.SourceType)
            .Select(g => new
            {
                Type = g.Key, Records = g.Select(p => p.SourceId).Distinct().Count(), Passages = g.Count(),
                WithVector = g.Count(p => p.Embedding != null)
            }).ToListAsync();
        var reachable = embeddings.Enabled && await embeddings.EmbedAsync(["test"], TimeSpan.FromSeconds(5)) is not null;
        return Ok(new
        {
            Embeddings = new { embeddings.Enabled, embeddings.Model, Reachable = reachable },
            Vectors = await db.SearchPassages.CountAsync(p => p.Embedding != null),
            Sources = byType,
            LastIndexedAt = await db.SearchPassages.MaxAsync(p => (DateTime?)p.IndexedAt)
        });
    }

    /// <summary>Full rebuild, in the background (RAG-08, Admin).</summary>
    [HttpPost("reindex")]
    [Authorize(Policy = "Admin")]
    public IActionResult Reindex()
    {
        queue.EnqueueAll();
        return Accepted(new { message = "Index rebuild started in the background." });
    }
}
