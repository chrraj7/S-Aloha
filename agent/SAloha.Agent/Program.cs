using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SAloha.Agent;
using SAloha.Agent.Inventory;

// Agent d'inventaire de S-Aloha (CFG-63, ADR-0026).
//   saloha-agent [run]      service : un rapport au démarrage, puis à l'intervalle du périmètre
//   saloha-agent once       un cycle (enrôlement au besoin, un rapport), pour vérifier l'installation
//   saloha-agent inventory  affiche le rapport qui serait envoyé, sans rien envoyer
//   saloha-agent version
// Options : --config <fichier> (sinon SALOHA_AGENT_CONFIG, sinon l'emplacement par défaut),
//           --identity <fichier> (sinon SALOHA_AGENT_IDENTITY).

var command = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "run";
string Option(string name, string? environment, string fallback)
{
    var at = Array.IndexOf(args, name);
    return at >= 0 && at + 1 < args.Length ? args[at + 1]
        : Environment.GetEnvironmentVariable(environment ?? "") is { Length: > 0 } fromEnv ? fromEnv : fallback;
}
var configPath = Option("--config", "SALOHA_AGENT_CONFIG", AgentConfig.DefaultPath);
var identityPath = Option("--identity", "SALOHA_AGENT_IDENTITY", IdentityStore.DefaultPath);

switch (command)
{
    case "version":
        Console.WriteLine(AgentInfo.Version);
        return 0;

    case "inventory":
        Console.WriteLine(JsonSerializer.Serialize(PostInventory.Collect(), new JsonSerializerOptions(JsonSerializerOptions.Web) { WriteIndented = true }));
        return 0;

    case "once":
    {
        using var factory = LoggerFactory.Create(b => b.AddSimpleConsole(o => o.SingleLine = true));
        using var runner = new AgentRunner(configPath, new IdentityStore(identityPath), PostInventory.Collect, new Schedule(),
            factory.CreateLogger("saloha-agent"));
        var cycle = await runner.RunAsync(CancellationToken.None);
        if (!cycle.Reported && cycle.Next == TimeSpan.Zero) cycle = await runner.RunAsync(CancellationToken.None);
        return cycle.Reported ? 0 : 1;
    }

    case "run":
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddWindowsService(o => o.ServiceName = "SAlohaAgent");
        builder.Services.AddSystemd();
        builder.Services.AddSingleton(new AgentPaths(configPath, identityPath));
        builder.Services.AddHostedService<AgentWorker>();
        await builder.Build().RunAsync();
        return 0;
    }

    default:
        Console.Error.WriteLine($"Commande inconnue : {command}. Attendu : run, once, inventory ou version.");
        return 2;
}
