using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Search;

/// <summary>
/// Hybrid search (ADR-0013, ADR-0022): PostgreSQL full text ("english" configuration in this edition) and similarity of
/// the bge-m3 vectors computed by pgvector in PostgreSQL, merged by reciprocal rank (RRF, k = 60). The lexical part finds
/// the exact terms (error codes, server names); the vector part, rewordings and other languages.
/// </summary>
public partial class HybridSearch(AppDbContext db, IEmbeddingClient embeddings, IConfiguration config,
    ILogger<HybridSearch> log)
{
    public const int RrfK = 60;
    private const int Candidates = 20;

    public record Hit(string Type, int Id, string Reference, string Title, string Status, string Snippet,
        double Score, bool Lexical, bool Semantic);

    /// <summary>
    /// Cosine similarity floor (RAG-07): without it, an unrelated search still brings back the "least distant" passages,
    /// presented as answers. 0.47: value calibrated on 2026-11-09 (RAG-10), with a margin over the queries without an
    /// answer, which come out around 0.42 to 0.45 with bge-m3.
    /// </summary>
    /// <summary>
    /// The last search could query the meaning (query vector obtained); false when the embeddings service is absent,
    /// down, or when the index has no vector (RAG-02). Read by assisted triage, whose reason says "by words alone"
    /// (TRI-03, TRI-08).
    /// </summary>
    public bool SemanticAvailable { get; private set; }

    private float MinSimilarity => float.TryParse(config["Search:MinSimilarity"], System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0.47f;

    /// <param name="query">Query of the vector part, and of the lexical part if <paramref name="lexicalQuery"/> is absent.</param>
    /// <param name="perimeters">
    /// RAG-13, PER-09: perimeters visible to the user, or <c>null</c> for all (Admin). The filter is in the queries, on
    /// the live record (its current perimeter, PER-07): filtering after the ranking left the list short, even empty,
    /// when the best ranked belonged to other perimeters. A published article is visible to everyone.
    /// </param>
    /// <param name="lexicalQuery">
    /// Separate lexical query: for similar cases, the title alone. As the terms are joined by OR, a whole description
    /// brings back passages that only share secondary words ("put", "minutes").
    /// </param>
    public async Task<List<Hit>> SearchAsync(string query, IReadOnlyCollection<string> types, IReadOnlyCollection<int>? perimeters,
        (string Type, int Id)? exclude, int limit, string? lexicalQuery = null)
    {
        var visible = perimeters?.ToArray();
        var lexical = await LexicalAsync(lexicalQuery ?? query, types, visible);
        var semantic = await SemanticAsync(query, types, visible);

        // Rank of a record in each list = rank of its best passage.
        var fused = new Dictionary<(string, int), (double Score, int Passage, bool Lex, bool Sem)>();
        void Add(IEnumerable<(string Type, int Id, int Passage)> ranked, bool isLexical)
        {
            var seen = new HashSet<(string, int)>();
            var rank = 0;
            foreach (var (type, id, passage) in ranked)
            {
                if (!seen.Add((type, id))) continue;
                var key = (type, id);
                fused.TryGetValue(key, out var f);
                fused[key] = (f.Score + 1.0 / (RrfK + rank + 1), f.Passage == 0 ? passage : f.Passage,
                    f.Lex || isLexical, f.Sem || !isLexical);
                rank++;
            }
        }
        Add(lexical, true);
        Add(semantic, false);

        var top = fused.Where(f => exclude is null || f.Key != exclude.Value)
            .OrderByDescending(f => f.Value.Score).Take(limit).ToList();
        var passageIds = top.Select(t => t.Value.Passage).ToList();
        var passages = await db.SearchPassages.AsNoTracking().Where(p => passageIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        return top.Where(t => passages.ContainsKey(t.Value.Passage)).Select(t =>
        {
            var p = passages[t.Value.Passage];
            return new Hit(p.SourceType, p.SourceId, p.Reference, p.Title, p.Status, Snippet(p.Text),
                Math.Round(t.Value.Score, 4), t.Value.Lex, t.Value.Sem);
        }).ToList();
    }

    /// <summary>
    /// Terms joined by OR: a long question ("similar cases" from a description) must not require all its words to be
    /// present; the ts_rank_cd ranking favours the passages that contain the most of them.
    /// </summary>
    private async Task<List<(string Type, int Id, int Passage)>> LexicalAsync(string query, IReadOnlyCollection<string> types, int[]? perimeters)
    {
        var terms = Words().Matches(query.ToLowerInvariant()).Select(m => m.Value).Where(w => w.Length >= 2).Distinct().Take(40).ToList();
        if (terms.Count == 0) return [];
        var tsquery = string.Join(" | ", terms);
        var passages = db.SearchPassages.AsNoTracking()
            .Where(p => types.Contains(p.SourceType) && p.SearchVector.Matches(EF.Functions.ToTsQuery("english", tsquery)));
        // Same rule as the vector query; "Published": shared article (ItemLinks, PER-09).
        if (perimeters is not null)
            passages = passages.Where(p =>
                (p.SourceType == "article" && db.KnowledgeArticles.Any(a => a.Id == p.SourceId && (a.Status == "Published" || perimeters.Contains(a.PerimeterId))))
                || (p.SourceType == "problem" && db.Problems.Any(x => x.Id == p.SourceId && perimeters.Contains(x.PerimeterId)))
                || (p.SourceType == "incident" && db.Incidents.Any(x => x.Id == p.SourceId && perimeters.Contains(x.PerimeterId))));
        return (await passages
            .OrderByDescending(p => p.SearchVector.RankCoverDensity(EF.Functions.ToTsQuery("english", tsquery)))
            .Take(Candidates).Select(p => new { p.SourceType, p.SourceId, p.Id }).ToListAsync())
            .Select(p => (p.SourceType, p.SourceId, p.Id)).ToList();
    }

    /// <summary>
    /// Nearest neighbours by cosine distance (pgvector's <c>&lt;=&gt;</c> operator), computed in PostgreSQL on the HNSW
    /// index of <c>EmbeddingVector</c> (ADR-0022): the vectors no longer live in the API's memory, and every process that
    /// reads the database sees the same index, without reloading. The iterative scan of the index
    /// (<c>hnsw.iterative_scan</c>) keeps a filter (type, floor) from emptying the list. A query of another dimension
    /// than the index (model changed) has no neighbours. This parameter requires pgvector 0.8.0 or later: if the vector
    /// query fails (older extension, database unavailable), the search stays lexical, without an error (RAG-02).
    /// </summary>
    private async Task<List<(string Type, int Id, int Passage)>> SemanticAsync(string query, IReadOnlyCollection<string> types, int[]? perimeters)
    {
        SemanticAvailable = false;
        if (!embeddings.Enabled || !await db.SearchPassages.AnyAsync(p => p.Embedding != null)) return [];
        // Short timeout: a search must not wait for a slow service; the lexical part answers alone.
        var vectors = await embeddings.EmbedAsync([query], TimeSpan.FromSeconds(5));
        if (vectors is null || vectors[0].Length != SearchPassage.Dimensions) return [];
        SemanticAvailable = true;
        var q = vectors[0];
        try
        {
            var kinds = types.ToArray();
            var maxDistance = 1.0 - MinSimilarity;
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SET LOCAL hnsw.iterative_scan = relaxed_order");
            // The neighbours first (ORDER BY … LIMIT, which the index serves), the floor afterwards: a distance filter in
            // the same WHERE clause sets the index aside (pgvector). The perimeter filter (RAG-13) stays in the same
            // clause: EXISTS under an OR do not become joins, they filter the index scan, which iterative_scan continues
            // until it finds enough visible neighbours.
            var all = perimeters is null;
            var ids = perimeters ?? [];
            var rows = await db.Database.SqlQuery<Neighbour>($"""
                WITH proches AS MATERIALIZED (
                    SELECT "Id" AS "PassageId", "SourceType", "SourceId",
                           "EmbeddingVector" <=> {q}::real[]::vector(1024) AS "Distance"
                    FROM "SearchPassages"
                    WHERE "SourceType" = ANY({kinds})
                      AND ({all}
                        OR ("SourceType" = 'article' AND EXISTS (SELECT 1 FROM "KnowledgeArticles" a
                              WHERE a."Id" = "SearchPassages"."SourceId" AND (a."Status" = 'Published' OR a."PerimeterId" = ANY({ids}))))
                        OR ("SourceType" = 'problem' AND EXISTS (SELECT 1 FROM "Problems" x
                              WHERE x."Id" = "SearchPassages"."SourceId" AND x."PerimeterId" = ANY({ids})))
                        OR ("SourceType" = 'incident' AND EXISTS (SELECT 1 FROM "Incidents" x
                              WHERE x."Id" = "SearchPassages"."SourceId" AND x."PerimeterId" = ANY({ids}))))
                    ORDER BY "EmbeddingVector" <=> {q}::real[]::vector(1024)
                    LIMIT {Candidates})
                SELECT "PassageId", "SourceType", "SourceId" FROM proches
                WHERE "Distance" <= {maxDistance}
                ORDER BY "Distance"
                """).ToListAsync();
            await tx.CommitAsync();
            // The 20 candidates are ranked again by their exact distance: relaxed_order only changes the order in which
            // the index finds them.
            return rows.Select(r => (r.SourceType, r.SourceId, r.PassageId)).ToList();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning(e, "Vector query impossible (pgvector 0.8.0 or later required): lexical search only.");
            SemanticAvailable = false;
            return [];
        }
    }

    private sealed class Neighbour
    {
        public int PassageId { get; set; }
        public string SourceType { get; set; } = "";
        public int SourceId { get; set; }
    }

    private static string Snippet(string text) => text.Length <= 280 ? text : text[..280].TrimEnd() + "…";

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();
}
