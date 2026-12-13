using SAloha.Features.Host;

namespace SAloha.Features.TicketTriage;

/// <summary>TRI-02: an incident being entered, and the agent's visible perimeters (TRI-11), which the API supplies.</summary>
public record DraftInput(string? Title, string? Description, int? ServiceId, int[]? ConfigurationItemIds, string? Category, string? Impact,
    string? OwnerType, string? OwnerId, int[]? Perimeters);

/// <summary>Suggestions for a draft, and close open incidents (identifiers), which the API filters by visibility.</summary>
public record DraftSuggestions(IReadOnlyList<Suggestion> Suggestions, IReadOnlyList<int> Related)
{
    public static readonly DraftSuggestions Empty = new([], []);
}

/// <summary>
/// Assisted ticket triage (key <c>assisted-ticket-triage</c>, docs/reference/assisted-ticket-triage.md).
/// After each save of an incident (event feed, TRI-02), it keeps its index of open incidents
/// up to date (TRI-06), draws from it the probable outages of the perimeter (TRI-05 to TRI-07), which it reports to the API, then reads
/// the incident, its linked CIs and its resolved neighbours within the incident's perimeter only (TRI-11) and delivers its
/// suggestions as proposals (OPT-14), which the agent decides. Nothing is ever applied on its own.
/// </summary>
public class TicketTriage(ApiClient api, EmbeddingClient embeddings, ILogger<TicketTriage> log) : IContainerFeature, IEventHandler, IEndpointFeature,
    IStatusFeature
{
    /// <summary>Close open incidents shown while typing: 5 at most, the most recent.</summary>
    public const int MaxRelated = 5;
    public const string FeatureKey = "assisted-ticket-triage";
    public const int EmbedBatch = 32;
    public string Key => FeatureKey;
    public string Feature => FeatureKey;
    public IReadOnlyCollection<string> Types { get; } = ["incident.created", "incident.updated", "incident.resolved", "incident.deleted"];

    /// <summary>Service catalogue and categories: reference data read again at most once a minute.</summary>
    private static readonly TimeSpan ReferenceAge = TimeSpan.FromMinutes(1);
    private (DateTime At, List<ServiceData> Services, List<CategoryData> Categories)? reference;

    /// <summary>Probable outages reported to the API, by perimeter: the members of each open group.</summary>
    private readonly Dictionary<int, List<IReadOnlyList<int>>> signaled = [];

    /// <summary>TRI-13: set by the Admin, read again with the reference data (at most once a minute).</summary>
    public TriageSettings Settings { get; private set; } = new();
    public CorrelationSettings Correlation { get; private set; } = new();
    public OpenIncidents Index { get; } = new();

    /// <summary>OPT-06: events have been purged since the cursor; the index starts again from a complete state.</summary>
    public async Task ResetAsync(CancellationToken ct)
    {
        await RebuildAsync(ct);
        foreach (var perimeter in Index.Perimeters) await CorrelateAsync(perimeter, ct);
    }

    public async Task HandleAsync(FeatureEvent e, CancellationToken ct)
    {
        if (e.EntityType != "incident") return;
        // First event since start-up: the index is rebuilt from the API (TRI-06), then the outages
        // of all perimeters are recomputed; the API does not notify again a group it knows.
        if (!Index.Built) await ResetAsync(ct);
        var read = e.Type == "incident.deleted" ? null : await api.IncidentAsync(e.EntityId, ct);
        var before = Index.Get(e.EntityId)?.PerimeterId;
        await UpdateIndexAsync(e.EntityId, read, ct);
        var perimeter = read?.Incident.PerimeterId ?? before ?? e.PerimeterId;
        var groups = perimeter is int p ? await CorrelateAsync(p, ct) : [];
        if (before is int moved && moved != perimeter) await CorrelateAsync(moved, ct);

        var incident = read?.Incident;
        // TRI-01: an incident deleted in the meantime, or no longer New or In progress, is not triaged.
        if (read is null || incident is null || !TriageRules.InScope.Contains(incident.Status) || string.IsNullOrWhiteSpace(incident.Title)) return;

        var (services, categories) = await ReferenceAsync(ct);   // settings included, before the number of neighbours
        var similar = await api.SimilarAsync(new SimilarQuery(incident.Title, incident.Description, [incident.PerimeterId], incident.Id,
            Settings.Neighbours), ct);
        var cis = await api.ConfigurationItemsAsync(read.ConfigurationItemIds, ct);
        var outage = groups.FirstOrDefault(g => g.Members.Contains(incident.Id));
        foreach (var s in TriageRules.Suggest(incident, similar, services, categories, cis, Settings, outage))
            await ProposeAsync(incident.Id, s, ct);
    }

    /// <summary>State of the open incidents index (TRI-06), for the administration page: built or not, size, catch-up.</summary>
    public object Status() => new { indexBuilt = Index.Built, openIncidents = Index.Count, rebuiltAt = Index.RebuiltAt };

    /// <summary>OPT-16: the API relays here the suggestions while typing (TRI-02), within 2 seconds.</summary>
    public void MapEndpoints(IEndpointRouteBuilder app) =>
        app.MapPost("/triage/suggest", async (DraftInput draft, CancellationToken ct) => Results.Json(await SuggestDraftAsync(draft, ct)));

    /// <summary>
    /// TRI-02, TRI-11: while typing, the neighbours are searched in the agent's visible perimeters; the
    /// close open incidents come from the index (TRI-05, TRI-06), in those same perimeters. If, with the
    /// draft, they reach the threshold of a probable outage, the High impact is suggested (TRI-04).
    /// </summary>
    public async Task<DraftSuggestions> SuggestDraftAsync(DraftInput draft, CancellationToken ct)
    {
        var title = draft.Title?.Trim() ?? "";
        if (title.Length < 4 || draft.Perimeters is not { Length: > 0 } perimeters) return DraftSuggestions.Empty;
        var incident = new IncidentData(0, perimeters[0], null, title, draft.Description, "New", draft.Category, draft.ServiceId,
            draft.Impact, draft.OwnerType, draft.OwnerId, null, DateTime.UtcNow);
        var (services, categories) = await ReferenceAsync(ct);   // settings included, before the number of neighbours
        var similar = await api.SimilarAsync(new SimilarQuery(title, draft.Description, perimeters, null, Settings.Neighbours), ct);
        var cis = await api.ConfigurationItemsAsync(draft.ConfigurationItemIds ?? [], ct);

        // Close open incidents: linked to the draft by the service, a CI or the meaning, within the window.
        var related = new List<OpenEntry>();
        if (Index.Built)
        {
            var text = OpenEntry.TextOf(incident);
            var vector = (await embeddings.EmbedAsync([text], ct))?[0];
            var probe = new OpenEntry(0, 0, draft.ServiceId, draft.ConfigurationItemIds ?? [], DateTime.UtcNow, "New", draft.Impact ?? "", text, vector);
            related = perimeters.SelectMany(p => Index.InPerimeter(p).Where(e => OpenIncidents.Linked(probe with { PerimeterId = p }, e, Correlation)))
                .OrderByDescending(e => e.CreatedAt).ToList();
        }
        var outage = related.Count + 1 >= Correlation.OutageThreshold
            ? new OutageGroup(perimeters[0], [.. related.Select(r => r.Id)], "service", null, $"{related.Count + 1} related open incidents, this one included")
            : null;
        var suggestions = TriageRules.Suggest(incident, similar, services, categories, cis, Settings, outage);
        return new DraftSuggestions(suggestions, related.Take(MaxRelated).Select(r => r.Id).ToList());
    }

    private async Task ProposeAsync(int incidentId, Suggestion s, CancellationToken ct)
    {
        var accepted = await api.ProposeAsync(new ProposalInput(FeatureKey, "incident", incidentId, s.Field, s.Value, s.Reasons, s.Cited, s.Confidence), ct);
        if (!accepted) log.LogInformation("Assisted triage: proposal {Field} refused by the API for incident {Id}.", s.Field, incidentId);
    }

    /// <summary>TRI-06: an open incident enters or stays in the index (its vector recomputed if its text changes); otherwise it leaves.</summary>
    private async Task UpdateIndexAsync(int id, IncidentRead? read, CancellationToken ct)
    {
        if (read is null || !OpenIncidents.Open.Contains(read.Incident.Status))
        {
            Index.Remove(id);
            return;
        }
        var text = OpenEntry.TextOf(read.Incident);
        var vector = Index.Get(id) is { } known && known.Text == text ? known.Vector : null;
        vector ??= (await embeddings.EmbedAsync([text], ct))?[0];
        Index.Upsert(OpenEntry.From(read, vector));
    }

    /// <summary>TRI-06: the index is rebuilt from the API, page after page, the vectors in batches.</summary>
    private async Task RebuildAsync(CancellationToken ct)
    {
        var reads = new List<IncidentRead>();
        int? after = 0;
        while (after is int from)
        {
            var page = await api.OpenIncidentsAsync(from, ct);
            reads.AddRange(page.Items);
            after = page.Next;
        }
        var entries = new List<OpenEntry>();
        foreach (var batch in reads.Chunk(EmbedBatch))
        {
            var vectors = await embeddings.EmbedAsync(batch.Select(r => OpenEntry.TextOf(r.Incident)).ToList(), ct);
            entries.AddRange(batch.Select((r, i) => OpenEntry.From(r, vectors?[i])));
        }
        Index.Replace(entries);
        log.LogInformation("Assisted triage: open incidents index rebuilt, {Count} incidents{Vectors}.", entries.Count,
            entries.Any(e => e.Vector is null) && entries.Count > 0 ? " (without meaning for some of them: embeddings service unavailable)" : "");
    }

    /// <summary>
    /// TRI-05 to TRI-07: the probable outages of a perimeter, compared with those already reported. A new or
    /// changed group is reported to the API, and its incidents receive the proposed High impact (TRI-04); a broken-up group is
    /// reported closed.
    /// </summary>
    private async Task<List<OutageGroup>> CorrelateAsync(int perimeter, CancellationToken ct)
    {
        var (services, _) = await ReferenceAsync(ct);
        var titles = services.Where(s => s.Title is not null).ToDictionary(s => s.Id, s => s.Title!);
        var groups = Settings.Outage ? OpenIncidents.Outages(Index.InPerimeter(perimeter), Correlation, titles) : [];
        var known = signaled.GetValueOrDefault(perimeter) ?? [];
        foreach (var g in groups.Where(g => !known.Any(k => k.SequenceEqual(g.Members))))
        {
            await api.SignalOutageAsync(new OutageSignal(FeatureKey, g.Members, g.Basis, g.ServiceId, g.Reasons), ct);
            foreach (var member in g.Members.Select(Index.Get).OfType<OpenEntry>().Where(m => TriageRules.InScope.Contains(m.Status)))
                if (TriageRules.OutageImpact(member.Id, member.Impact, g) is { } impact) await ProposeAsync(member.Id, impact, ct);
        }
        foreach (var gone in known.Where(k => !groups.Any(g => g.Members.Intersect(k).Any())))
            await api.SignalOutageAsync(new OutageSignal(FeatureKey, gone, null, null, null, Closed: true), ct);
        signaled[perimeter] = groups.Select(g => g.Members).ToList();
        return groups;
    }

    private async Task<(List<ServiceData>, List<CategoryData>)> ReferenceAsync(CancellationToken ct)
    {
        if (reference is { } r && DateTime.UtcNow - r.At < ReferenceAge) return (r.Services, r.Categories);
        var services = await api.ServicesAsync(ct);
        var categories = await api.CategoriesAsync("incident", ct);
        if (await api.TriageSettingsAsync(ct) is { } s)
        {
            Settings = new TriageSettings(s.Neighbours, s.MinVoters, s.MinSharePercent / 100.0, s.SuggestCategory, s.SuggestService, s.SuggestGroup,
                s.SuggestImpact, s.SuggestOutage);
            Correlation = new CorrelationSettings(s.CorrelationWindowMinutes, s.OutageThreshold, s.CorrelationMinSimilarity);
        }
        reference = (DateTime.UtcNow, services, categories);
        return (services, categories);
    }
}
