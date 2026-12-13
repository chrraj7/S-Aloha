using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SAloha.Api.Core.Attachments;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Search;

/// <summary>
/// Indexing queue: saving an article, a problem or an incident does not wait for the computation of the vectors
/// (several seconds); it is indexed again in the background, one at a time (RAG-03).
/// </summary>
public class IndexQueue
{
    public const string All = "*";
    private readonly Channel<(string Type, int Id)> _channel = Channel.CreateUnbounded<(string, int)>();
    public void Enqueue(string type, int id) => _channel.Writer.TryWrite((type, id));
    public void EnqueueAll() => _channel.Writer.TryWrite((All, 0));
    public ChannelReader<(string Type, int Id)> Reader => _channel.Reader;
}

/// <summary>Consumer of the queue; at start-up, builds the index if it is empty or without vectors.</summary>
public class IndexWorker(IServiceScopeFactory scopes, IndexQueue queue, ILogger<IndexWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var embeddings = scope.ServiceProvider.GetRequiredService<IEmbeddingClient>();
            var empty = !await db.SearchPassages.AnyAsync(ct);
            // Vectors missing although the service is configured: it was absent during an earlier indexing, catch up.
            var missing = embeddings.Enabled && await db.SearchPassages.AnyAsync(p => p.Embedding == null, ct);
            if (empty || missing) queue.EnqueueAll();
        }

        await foreach (var (type, id) in queue.Reader.ReadAllAsync(ct))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var indexer = scope.ServiceProvider.GetRequiredService<SearchIndexer>();
                if (type == IndexQueue.All) await indexer.ReindexAllAsync(ct);
                else await indexer.ReindexAsync(type, id, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The index is derived: a failure must never block the business process.
                logger.LogError(ex, "Indexing of {Type} {Id} failed.", type, id);
            }
        }
    }
}

/// <summary>
/// Spots, at each EF save, the articles, problems and incidents added, changed or deleted, and queues them once the
/// save has succeeded (the identifier of an addition is only known afterwards). An attachment uploaded or removed puts
/// its record back in the queue (RAG-12).
/// </summary>
public class SearchIndexInterceptor(IndexQueue queue) : SaveChangesInterceptor
{
    private readonly ConditionalWeakTable<DbContext, List<object>> _pending = new();

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData e, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Collect(e.Context);
        return base.SavingChangesAsync(e, result, ct);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData e, InterceptionResult<int> result)
    {
        Collect(e.Context);
        return base.SavingChanges(e, result);
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData e, int result, CancellationToken ct = default)
    {
        Flush(e.Context);
        return base.SavedChangesAsync(e, result, ct);
    }

    public override int SavedChanges(SaveChangesCompletedEventData e, int result)
    {
        Flush(e.Context);
        return base.SavedChanges(e, result);
    }

    private void Collect(DbContext? context)
    {
        if (context is null) return;
        var changed = context.ChangeTracker.Entries()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                        && (SearchSources.TypeOf(x.Entity) is not null
                            || x.Entity is Attachment a && SearchSources.Types.Contains(a.TargetType)))
            .Select(x => x.Entity).ToList();
        if (changed.Count > 0) _pending.AddOrUpdate(context, changed);
    }

    private void Flush(DbContext? context)
    {
        if (context is null || !_pending.TryGetValue(context, out var entities)) return;
        _pending.Remove(context);
        foreach (var entity in entities)
        {
            if (entity is Attachment a) { queue.Enqueue(a.TargetType, a.TargetId); continue; }
            var id = (int)context.Entry(entity).Property("Id").CurrentValue!;
            queue.Enqueue(SearchSources.TypeOf(entity)!, id);
        }
    }
}
