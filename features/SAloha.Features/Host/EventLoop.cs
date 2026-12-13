using System.Threading.Channels;

namespace SAloha.Features.Host;

/// <summary>A feature that reads the API's event feed (OPT-12): the types it handles.</summary>
public interface IEventHandler
{
    string Feature { get; }
    IReadOnlyCollection<string> Types { get; }
    Task HandleAsync(FeatureEvent e, CancellationToken ct);
    /// <summary>The cursor came before the purged events (<c>gap</c>): start again from a complete state (OPT-06).</summary>
    Task ResetAsync(CancellationToken ct) => Task.CompletedTask;
}

/// <summary>
/// Reading of the API's event feed (OPT-12), at its own pace: <c>GET /internal/events?after=</c>, page
/// after page, then a pause when it is up to date. The cursor lives in memory: at start-up, the container
/// reads again the feed kept by the API (7 days), and so catches up on what it missed while stopped; a proposal
/// delivered again identically is not recreated (OPT-14). Each feature has its queue and its runner
/// (OPT-28): a long processing of one does not delay the other, and a failure stops only the event.
/// </summary>
public class EventLoop(ApiClient api, IEnumerable<IEventHandler> handlers, IConfiguration config, ILogger<EventLoop> log) : BackgroundService
{
    public const int PageSize = 500;

    private TimeSpan Poll => TimeSpan.FromMilliseconds(config.GetValue("Events:PollMilliseconds", 5000));
    /// <summary>No feature enabled (403) or API unreachable: we come back later.</summary>
    private TimeSpan Idle => TimeSpan.FromMilliseconds(config.GetValue("Events:IdleMilliseconds", 30000));

    /// <summary>Last event read; 0 at start-up.</summary>
    public long Cursor { get; private set; }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var all = handlers.ToList();
        if (!api.Configured || all.Count == 0)
        {
            log.LogWarning("Api:Url missing or no feature registered: the event feed is not read.");
            return;
        }
        var queues = all.ToDictionary(h => h, _ => Channel.CreateUnbounded<FeatureEvent>(new UnboundedChannelOptions { SingleReader = true }));
        var workers = queues.Select(q => Task.Run(() => WorkAsync(q.Key, q.Value.Reader, stop), stop)).ToList();
        try
        {
            while (!stop.IsCancellationRequested)
            {
                var wait = await ReadPageAsync(all, queues, stop);
                if (wait > TimeSpan.Zero) await Task.Delay(wait, stop);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally
        {
            foreach (var q in queues.Values) q.Writer.TryComplete();
        }
        await Task.WhenAll(workers.Select(w => w.ContinueWith(_ => { }, TaskScheduler.Default)));
    }

    /// <summary>Reads a page and dispatches it; returns the pause to observe before the next one.</summary>
    private async Task<TimeSpan> ReadPageAsync(List<IEventHandler> all, Dictionary<IEventHandler, Channel<FeatureEvent>> queues, CancellationToken stop)
    {
        EventsPage? page;
        try
        {
            page = await api.EventsAsync(Cursor, PageSize, stop);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stop.IsCancellationRequested)
        {
            log.LogWarning("Event feed unreadable ({Error}): retrying in {Seconds} s.", ex.Message.Split('\n')[0], Idle.TotalSeconds);
            return Idle;
        }
        if (page is null) return Idle;   // 403: no enabled feature reads the feed
        if (page.Gap)
        {
            log.LogWarning("Event feed: events were purged after cursor {Cursor}; reading the full state.", Cursor);
            foreach (var h in all) await h.ResetAsync(stop);
        }
        foreach (var e in page.Events)
            foreach (var h in all.Where(h => h.Types.Contains(e.Type)))
                await queues[h].Writer.WriteAsync(e, stop);
        Cursor = Math.Max(Cursor, page.Next);
        return page.Events.Count >= PageSize ? TimeSpan.Zero : Poll;
    }

    private async Task WorkAsync(IEventHandler handler, ChannelReader<FeatureEvent> reader, CancellationToken stop)
    {
        await foreach (var e in reader.ReadAllAsync(stop))
        {
            try
            {
                await handler.HandleAsync(e, stop);
            }
            catch (Exception ex) when (!stop.IsCancellationRequested)
            {
                log.LogWarning("{Feature}: event {Id} ({Type} {EntityType} {EntityId}) not handled: {Error}",
                    handler.Feature, e.Id, e.Type, e.EntityType, e.EntityId, ex.Message.Split('\n')[0]);
            }
        }
    }
}
