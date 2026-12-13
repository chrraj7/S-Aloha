using System.Collections.Concurrent;

namespace SAloha.Api.Core.Administration;

/// <summary>
/// ADM-20: last pass of each background task (alert reading, discovery scheduler, audit log purge),
/// for the Health page. In memory: a restart starts from zero, which the page says ("not run yet
/// since start-up").
/// </summary>
public class Heartbeats
{
    public record Beat(DateTime At, bool Ok, string? Message);

    private readonly ConcurrentDictionary<string, Beat> _beats = new();

    public void Record(string task, bool ok, string? message = null) => _beats[task] = new Beat(DateTime.UtcNow, ok, message);

    public Beat? Last(string task) => _beats.GetValueOrDefault(task);
}
