using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Features;

/// <summary>Features enabled by the Admin (OPT-04), read from the database and kept 30 seconds at most.</summary>
public interface IFeatureGate
{
    Task<IReadOnlySet<string>> EnabledAsync(CancellationToken ct = default);
    Task<bool> IsEnabledAsync(string key, CancellationToken ct = default);
    /// <summary>After enabling or switching off: the next read starts again from the database.</summary>
    void Invalidate();
}

public class FeatureGate(IServiceScopeFactory scopes) : IFeatureGate
{
    /// <summary>OPT-04: switching off takes effect in less than 30 seconds, even for another instance of the API.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);
    private sealed record Snapshot(IReadOnlySet<string> Keys, DateTime At);
    // A reference is read and written in one go: two simultaneous requests read the database twice at worst.
    private volatile Snapshot? cache;

    public async Task<IReadOnlySet<string>> EnabledAsync(CancellationToken ct = default)
    {
        if (cache is { } c && DateTime.UtcNow - c.At < MaxAge) return c.Keys;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var known = FeatureCatalog.All.Select(f => f.Key).ToList();
        IReadOnlySet<string> keys = (await db.OptionalFeatures.AsNoTracking().Where(f => f.Enabled && known.Contains(f.Key))
            .Select(f => f.Key).ToListAsync(ct)).ToHashSet();
        cache = new Snapshot(keys, DateTime.UtcNow);
        return keys;
    }

    public async Task<bool> IsEnabledAsync(string key, CancellationToken ct = default) => (await EnabledAsync(ct)).Contains(key);

    public void Invalidate() => cache = null;
}

/// <summary>
/// OPT-04: a route of a feature switched off does not exist (404), whatever the role.
/// Set on the controller or the action: <c>[RequiresFeature(FeatureCatalog.AssistedTriage)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequiresFeatureAttribute(string key) : Attribute, IAsyncActionFilter
{
    public string Key { get; } = FeatureCatalog.ByKey(key)?.Key ?? throw new ArgumentException($"Unknown feature: {key}", nameof(key));

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var gate = context.HttpContext.RequestServices.GetRequiredService<IFeatureGate>();
        if (!await gate.IsEnabledAsync(Key, context.HttpContext.RequestAborted))
        {
            context.Result = new NotFoundResult();
            return;
        }
        await next();
    }
}
