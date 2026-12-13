using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SAloha.Agent.Inventory;

namespace SAloha.Agent;

public sealed record AgentPaths(string Config, string Identity);

/// <summary>
/// Agent service (Windows service under <c>LocalService</c>, systemd unit under a dedicated
/// system account): one cycle at start-up, then at the pace of <see cref="Schedule"/> (CFG-61).
/// </summary>
public sealed class AgentWorker(AgentPaths paths, ILogger<AgentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("S-Aloha inventory agent {Version}: configuration {File}.", AgentInfo.Version, paths.Config);
        using var runner = new AgentRunner(paths.Config, new IdentityStore(paths.Identity), PostInventory.Collect, new Schedule(), logger);
        while (!stoppingToken.IsCancellationRequested)
        {
            var cycle = await runner.RunAsync(stoppingToken);
            try { await Task.Delay(cycle.Next, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
