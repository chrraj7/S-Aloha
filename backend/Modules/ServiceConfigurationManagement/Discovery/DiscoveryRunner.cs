using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

/// <summary>Queue of scan tasks to run: one at a time, in order of arrival (CFG-46).</summary>
public class DiscoveryQueue
{
    private readonly Channel<int> _channel = Channel.CreateUnbounded<int>();
    public void Enqueue(int jobId) => _channel.Writer.TryWrite(jobId);
    public ChannelReader<int> Reader => _channel.Reader;
}

/// <summary>Window and frequency of a task (CFG-46), in the organisation's local time.</summary>
public static class ScanWindow
{
    /// <summary>Is the instant <paramref name="local"/> within the window? A window can cross midnight (20:00–06:00).</summary>
    public static bool Contains(TimeOnly? start, TimeOnly? end, TimeOnly local)
    {
        if (start is not { } s || end is not { } e || s == e) return true;
        return s < e ? local >= s && local < e : local >= s || local < e;
    }

    /// <summary>Scheduled task to launch: active, not already queued or running, within its window, due.</summary>
    public static bool IsDue(DiscoveryJob job, DateTime utcNow, TimeZoneInfo zone) =>
        job.IsActive && job.FrequencyHours > 0
        && job.LastStatus is not (DiscoveryJob.Queued or DiscoveryJob.Running)
        && (job.LastRunAt is null || utcNow - job.LastRunAt.Value >= TimeSpan.FromHours(job.FrequencyHours))
        && Contains(job.WindowStart, job.WindowEnd, TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone)));
}

/// <summary>
/// Running a task: decrypts its credential, launches the collector of its type within a bounded
/// time, brings the observations into the staging area (CFG-40) and records the result. The
/// failure message never repeats the secret.
/// </summary>
public class DiscoveryRunner(AppDbContext db, IEnumerable<IDiscoveryCollector> collectors, CredentialVault vault,
    MatchingEngine matching, IConfiguration config, ILogger<DiscoveryRunner> logger)
{
    public async Task RunAsync(int jobId, CancellationToken ct)
    {
        var job = await db.Set<DiscoveryJob>().Include(j => j.Credential).FirstOrDefaultAsync(j => j.Id == jobId, ct);
        if (job is null) return;
        // O2: one trace per run (scan type, result, number of devices seen).
        using var activity = Core.Observability.Telemetry.Source.StartActivity("Discovery: " + job.ScanType);
        activity?.SetTag("saloha.discovery.scan_type", job.ScanType);
        job.LastStatus = DiscoveryJob.Running;
        job.LastError = null;
        await db.SaveChangesAsync(ct);
        try
        {
            var collector = collectors.FirstOrDefault(c => c.ScanType == job.ScanType)
                            ?? throw new InvalidOperationException($"No collector for type “{job.ScanType}”.");
            var secret = job.Credential is { } cred ? vault.Unprotect(cred.EncryptedSecret) : null;
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(TimeSpan.FromMinutes(config.GetValue("Discovery:JobTimeoutMinutes", 30)));
            var context = new CollectContext(job, job.Credential, secret, config.GetValue("Discovery:MaxConcurrency", 10));
            var observations = await collector.CollectAsync(context, limit.Token);
            var result = await matching.IngestAsync(job, observations, ct);
            job.LastStatus = DiscoveryJob.Succeeded;
            job.LastFoundCount = result.Seen;
            logger.LogInformation("Discovery “{Name}”: {Seen} device(s), {Added} new, {Auto} reconciled, {Conflicts} conflict(s).",
                job.Name, result.Seen, result.Added, result.AutoReconciled, result.Conflicts);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            db.ChangeTracker.Clear();
            job = await db.Set<DiscoveryJob>().FirstAsync(j => j.Id == jobId, CancellationToken.None);
            job.LastStatus = DiscoveryJob.Failed;
            var message = ex is OperationCanceledException ? "Maximum scan duration exceeded." : ex.Message;
            job.LastError = message.Length > 500 ? message[..500] : message;
            logger.LogWarning(ex, "Discovery “{Name}” failed", job.Name);
        }
        job.LastRunAt = DateTime.UtcNow;
        await db.SaveChangesAsync(CancellationToken.None);
        activity?.SetTag("saloha.result", job.LastStatus);
        Core.Observability.Telemetry.DiscoveryRuns.Add(1, new KeyValuePair<string, object?>("scan_type", job.ScanType),
            new KeyValuePair<string, object?>("result", job.LastStatus));
        if (job.LastFoundCount is { } seen) Core.Observability.Telemetry.DiscoveredAssets.Add(seen, new KeyValuePair<string, object?>("scan_type", job.ScanType));
    }
}

/// <summary>
/// Background service of discovery: runs the queue and, every <c>Discovery:IntervalMinutes</c>
/// (5 by default; 0: no scheduled launch), puts the due tasks into it. At start-up, a task
/// interrupted by a shutdown is recorded as failed and a queued task is put back.
/// </summary>
public class DiscoveryWorker(IServiceScopeFactory scopes, DiscoveryQueue queue, IConfiguration config,
    Core.Administration.Heartbeats heartbeats, ILogger<DiscoveryWorker> logger, Core.Organisation.OrganisationClock clock)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await RecoverAsync(ct);
        var minutes = config.GetValue("Discovery:IntervalMinutes", 5);
        await Task.WhenAll(ConsumeAsync(ct), minutes > 0 ? ScheduleAsync(TimeSpan.FromMinutes(minutes), ct) : Task.CompletedTask);
    }

    private async Task RecoverAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            foreach (var job in await db.Set<DiscoveryJob>()
                         .Where(j => j.LastStatus == DiscoveryJob.Running || j.LastStatus == DiscoveryJob.Queued).ToListAsync(ct))
            {
                if (job.LastStatus == DiscoveryJob.Queued) { queue.Enqueue(job.Id); continue; }
                job.LastStatus = DiscoveryJob.Failed;
                job.LastError = "Scan interrupted by an API shutdown.";
            }
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Discovery: recovery of interrupted jobs failed.");
        }
    }

    private async Task ConsumeAsync(CancellationToken ct)
    {
        await foreach (var jobId in queue.Reader.ReadAllAsync(ct))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<DiscoveryRunner>().RunAsync(jobId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Discovery: run of job {Id} failed.", jobId);
            }
        }
    }

    private async Task ScheduleAsync(TimeSpan every, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                // ORG-17: the scan windows follow the organisation's time zone, read again at each pass.
                var zone = clock.Zone;
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = DateTime.UtcNow;
                foreach (var job in (await db.Set<DiscoveryJob>().Where(j => j.IsActive && j.FrequencyHours > 0).ToListAsync(ct))
                             .Where(j => ScanWindow.IsDue(j, now, zone)))
                {
                    job.LastStatus = DiscoveryJob.Queued;
                    await db.SaveChangesAsync(ct);
                    queue.Enqueue(job.Id);
                }
                heartbeats.Record("discovery", true);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Discovery: scheduling failed.");
                heartbeats.Record("discovery", false, ex.Message.Split('\n')[0]);
            }
            await Task.Delay(every, ct);
        }
    }
}
