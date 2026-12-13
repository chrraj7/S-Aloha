using System.ComponentModel.DataAnnotations;

namespace SAloha.Api.Core.Features;

/// <summary>
/// An optional feature (OPT-01, ADR-0023): its stable key, its container and its dependencies. The computation of
/// the feature runs in its container, never in the API.
/// </summary>
public record FeatureDefinition(string Key, string Name, string Container, string[] Requires, string[] Optional);

public static class FeatureCatalog
{
    public const string AssistedTriage = "assisted-ticket-triage", AssistedCmdb = "assisted-cmdb", McpServer = "mcp-server",
        AssistedDrafting = "assisted-drafting";

    /// <summary>Common container of the optional features, and the MCP server's own container (ADR-0024).</summary>
    public const string FeaturesContainer = "features", McpContainer = "mcp";

    /// <summary>
    /// Dependencies: embeddings service (optional for triage), language model (required for the assisted CMDB and
    /// assisted drafting, OPT-03).
    /// </summary>
    public const string Embeddings = "embeddings", LanguageModel = "language-model";

    public static readonly FeatureDefinition[] All =
    [
        new(AssistedTriage, "Assisted ticket triage", FeaturesContainer, [], [Embeddings]),
        new(AssistedCmdb, "Assisted CMDB", FeaturesContainer, [LanguageModel], []),
        new(McpServer, "MCP server", McpContainer, [], []),
        // RED-01 (ADR-0030): drafts of articles and of major incident reviews, returned as proposals.
        new(AssistedDrafting, "Assisted drafting", FeaturesContainer, [LanguageModel], []),
    ];

    public static FeatureDefinition? ByKey(string? key) => All.FirstOrDefault(f => f.Key == key);
}

/// <summary>State of a feature chosen by the Admin; one row per feature enabled at least once.</summary>
public class OptionalFeature
{
    [Key, MaxLength(40)] public string Key { get; set; } = "";
    public bool Enabled { get; set; }
    public DateTime? UpdatedAt { get; set; }
    [MaxLength(200)] public string? UpdatedBy { get; set; }
    /// <summary>OPT-02, TRI-13: settings specific to the feature, as JSON; null: default values.</summary>
    public string? SettingsJson { get; set; }
}

public record FeatureSwitchDto(bool Enabled);

/// <summary>State of a container at the last check (OPT-01, OPT-02).</summary>
public record ContainerState(string Container, bool Configured, bool Reachable, bool TokenAccepted, string? Version,
    string[] Features, string Message, DateTime CheckedAt)
{
    /// <summary>State specific to each feature, as the container returns it (triage index, TRI-06); empty otherwise.</summary>
    public Dictionary<string, System.Text.Json.JsonElement> Status { get; init; } = [];

    public bool Declares(string key) => Configured && Reachable && TokenAccepted && Features.Contains(key);
}

public record DependencyState(string Key, string Name, bool Required, bool Ok, string Message);

/// <summary>A feature as the administration page shows it (OPT-02).</summary>
public record FeatureView(string Key, string Name, string Container, string State, bool Available, ContainerState ContainerState,
    List<DependencyState> Dependencies, DateTime? UpdatedAt, string? UpdatedBy)
{
    public const string Unavailable = "Unavailable", Off = "Off", On = "On";
}
