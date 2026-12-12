using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Search;

namespace SAloha.Api.Core.Features;

/// <summary>
/// État des fonctionnalités optionnelles (OPT-01 à OPT-03, OPT-05) : conteneur contrôlé, dépendances,
/// choix de l'Admin. Partagé par la page d'administration et la page Santé (OPT-07).
/// </summary>
public class FeatureStatus(AppDbContext db, ContainerProbe probe, IEmbeddingClient embeddings)
{
    public async Task<Dictionary<string, ContainerState>> ContainersAsync(CancellationToken ct = default)
    {
        var states = new Dictionary<string, ContainerState>();
        foreach (var container in FeatureCatalog.All.Select(f => f.Container).Distinct())
            states[container] = await probe.ProbeAsync(container, ct);
        return states;
    }

    public async Task<DependencyState> DependencyAsync(string key, bool required, CancellationToken ct = default)
    {
        switch (key)
        {
            case FeatureCatalog.Embeddings:
                if (!embeddings.Enabled)
                    return new(key, "Embeddings service", required, false, "Not configured: neighbours by keywords only, no correlation by meaning.");
                var ok = await embeddings.EmbedAsync(["test"], TimeSpan.FromSeconds(5), ct) is not null;
                return new(key, "Embeddings service", required, ok, ok ? $"Model {embeddings.Model} reachable."
                    : $"Model {embeddings.Model} unreachable: neighbours by keywords only, no correlation by meaning.");
            case FeatureCatalog.LanguageModel:
                // OPT-20 : réglé et activé par l'Admin ; l'essai (OPT-26) dit s'il répond.
                var lm = await db.LanguageModelSettings.AsNoTracking().FirstOrDefaultAsync(ct);
                return lm is { Ready: true }
                    ? new(key, "Language model", required, true, $"Model {lm.Model} set ({lm.Location.ToLowerInvariant()}).")
                    : new(key, "Language model", required, false, lm is null || lm.Url == "" ? "Not set." : "Set but switched off.");
            default:
                return new(key, key, required, false, "Unknown dependency.");
        }
    }

    public async Task<List<DependencyState>> DependenciesAsync(FeatureDefinition feature, CancellationToken ct = default)
    {
        var list = new List<DependencyState>();
        foreach (var key in feature.Requires) list.Add(await DependencyAsync(key, true, ct));
        foreach (var key in feature.Optional) list.Add(await DependencyAsync(key, false, ct));
        return list;
    }

    public async Task<List<FeatureView>> ViewsAsync(CancellationToken ct = default)
    {
        var containers = await ContainersAsync(ct);
        var rows = await db.OptionalFeatures.AsNoTracking().ToDictionaryAsync(f => f.Key, ct);
        var views = new List<FeatureView>();
        foreach (var feature in FeatureCatalog.All)
        {
            var container = containers[feature.Container];
            var row = rows.GetValueOrDefault(feature.Key);
            var available = container.Declares(feature.Key);
            // OPT-05 : activée reste activée, même si le conteneur ne répond plus.
            var state = row?.Enabled == true ? FeatureView.On : available ? FeatureView.Off : FeatureView.Unavailable;
            views.Add(new FeatureView(feature.Key, feature.Name, feature.Container, state, available, container,
                await DependenciesAsync(feature, ct), row?.UpdatedAt, row?.UpdatedBy));
        }
        return views;
    }

    /// <summary>OPT-03 : motif du refus d'activer, ou null si l'activation est permise.</summary>
    public static string? ActivationRefusal(FeatureDefinition feature, ContainerState container, List<DependencyState> dependencies)
    {
        var name = $"Container “{feature.Container}”";
        if (!container.Configured)
            return $"{name} not configured ({(feature.Container == FeatureCatalog.McpContainer ? "Mcp:Url" : "Features:Url")}): feature unavailable.";
        if (!container.Reachable) return $"{name} unreachable: {container.Message}";
        if (!container.TokenAccepted) return $"{name} : {container.Message}";
        if (!container.Features.Contains(feature.Key))
            return $"{name}{(container.Version is null ? "" : $" (version {container.Version})")}: it does not offer “{feature.Name}”.";
        var missing = dependencies.Where(d => d.Required && !d.Ok).ToList();
        return missing.Count == 0 ? null : $"Missing dependency: {string.Join(" ; ", missing.Select(d => $"{d.Name} — {d.Message}"))}";
    }
}
