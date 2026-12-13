using System.Collections.Concurrent;
using SAloha.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace SAloha.Api.Tests;

/// <summary>
/// Test collector: returns the observations prepared for the task's target, without
/// touching the network or the directory, and keeps the secret received (decrypted by the vault).
/// </summary>
public class FakeCollector(string scanType) : IDiscoveryCollector
{
    public static readonly ConcurrentDictionary<string, List<Observation>> Observations = new();
    public static readonly ConcurrentDictionary<string, string?> SecretsReceived = new();

    public string ScanType => scanType;

    public Task<List<Observation>> CollectAsync(CollectContext context, CancellationToken ct)
    {
        SecretsReceived[context.Job.TargetRange] = context.Secret;
        return Task.FromResult(Observations.GetValueOrDefault(context.Job.TargetRange) ?? []);
    }
}
