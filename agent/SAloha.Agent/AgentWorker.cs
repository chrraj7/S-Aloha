using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SAloha.Agent.Inventory;

namespace SAloha.Agent;

public sealed record AgentPaths(string Config, string Identity);

/// <summary>
/// Service de l'agent (service Windows sous <c>LocalService</c>, unité systemd sous un compte
/// système dédié) : un cycle au démarrage, puis au rythme de <see cref="Schedule"/> (CFG-61).
/// </summary>
public sealed class AgentWorker(AgentPaths paths, ILogger<AgentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Agent d'inventaire S-Aloha {Version} : configuration {Fichier}.", AgentInfo.Version, paths.Config);
        using var runner = new AgentRunner(paths.Config, new IdentityStore(paths.Identity), PostInventory.Collect, new Schedule(), logger);
        while (!stoppingToken.IsCancellationRequested)
        {
            var cycle = await runner.RunAsync(stoppingToken);
            try { await Task.Delay(cycle.Next, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
