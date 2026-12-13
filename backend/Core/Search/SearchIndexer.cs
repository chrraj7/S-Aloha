using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Platform;

namespace SAloha.Api.Core.Search;

/// <summary>Updates the passages of a record (or of all) and their vectors.</summary>
public class SearchIndexer(AppDbContext db, IEmbeddingClient embeddings, ObjectStorage storage, ILogger<SearchIndexer> logger)
{
    /// <summary>
    /// Indexes a record again: its old passages are removed, then created again if it is (still) eligible. Without an
    /// embeddings service, the passages are created without a vector: they stay findable by the lexical search (RAG-02).
    /// </summary>
    public async Task ReindexAsync(string type, int id, CancellationToken ct = default)
    {
        var old = await db.SearchPassages.Where(p => p.SourceType == type && p.SourceId == id).ToListAsync(ct);
        db.SearchPassages.RemoveRange(old);

        var doc = await SearchSources.IndexableAsync(db, type, id);
        var passages = new List<SearchPassage>();
        if (doc is not null)
        {
            var chunks = Chunker.Split(doc.Text);
            if (chunks.Count == 0) chunks.Add(doc.Title);
            chunks.AddRange(await AttachmentChunksAsync(type, id, ct));
            // The title goes with each passage into the vector: an isolated passage ("Restart the service") only makes
            // sense with its subject.
            var vectors = await embeddings.EmbedAsync(chunks.Select(c => doc.Title + "\n" + c).ToList(), TimeSpan.FromSeconds(120), ct);
            passages = chunks.Select((c, i) => new SearchPassage
            {
                SourceType = type, SourceId = id, Reference = doc.Reference, Title = Truncate(doc.Title, 200),
                Status = doc.Status, Ordinal = i, Text = c,
                Embedding = vectors?[i], EmbeddingModel = vectors is null ? null : embeddings.Model
            }).ToList();
            db.SearchPassages.AddRange(passages);
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// RAG-12: passages of the text of the record's attachments, each prefixed with the file name; they follow its
    /// statuses (RAG-01) and its rights (RAG-13). Storage switched off or unreadable file: the attachment is skipped, the
    /// record stays indexed (RAG-03).
    /// </summary>
    private async Task<List<string>> AttachmentChunksAsync(string type, int id, CancellationToken ct)
    {
        var files = (await db.Attachments.AsNoTracking().Where(a => a.TargetType == type && a.TargetId == id)
            .OrderBy(a => a.Id).ToListAsync(ct)).Where(a => AttachmentText.Supported(a.FileName)).ToList();
        var chunks = new List<string>();
        if (files.Count == 0) return chunks;
        var settings = await storage.SettingsAsync();
        if (!ObjectStorage.Ready(settings)) return chunks;
        foreach (var file in files)
        {
            try
            {
                await using var content = await storage.GetAsync(settings!, file.StorageKey, ct);
                var text = await AttachmentText.ExtractAsync(file.FileName, content, ct);
                chunks.AddRange(Chunker.Split(text).Select(c => $"Attachment: {file.FileName}\n{c}"));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Attachment {Id} of {Type} {Record} not indexed: {Error}", file.Id, type, id, ex.Message.Split('\n')[0]);
            }
        }
        return chunks;
    }

    /// <summary>Rebuilds the whole index (start-up on an empty index, request from an administrator).</summary>
    public async Task ReindexAllAsync(CancellationToken ct = default)
    {
        await db.SearchPassages.ExecuteDeleteAsync(ct);
        var count = 0;
        foreach (var type in SearchSources.Types)
            foreach (var id in await SearchSources.IdsAsync(db, type))
            {
                await ReindexAsync(type, id, ct);
                count++;
            }
        logger.LogInformation("Search index rebuilt: {Count} record(s) examined.", count);
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}
