using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Features.Host;

// Views of the public API read on the internal port (OPT-13, ADR-0016): only the fields the
// container uses; the others are ignored on reading.
public record IncidentData(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status,
    string? Category, int? ServiceId, string? Impact, string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    DateTime CreatedAt = default);
public record IncidentRead(IncidentData Incident, List<int> ConfigurationItemIds);
public record OpenPage(List<IncidentRead> Items, int? Next);
/// <summary>TRI-07: group reported to the API; <c>Closed</c>: it has broken up.</summary>
public record OutageSignal(string Feature, IReadOnlyList<int> Members, string? Basis, int? ServiceId, string? Reasons, bool Closed = false);
public record Neighbour(double Score, bool Lexical, bool Semantic, IncidentData Incident);
public record SimilarResult(bool Semantic, List<Neighbour> Neighbours);
public record SimilarQuery(string? Title, string? Description, int[] Perimeters, int? ExcludeId, int Limit);
public record ServiceData(int Id, string? Reference, string? Title, string? Status, string? Criticality);
public record CiData(int Id, string? Reference, string? Title, string? Criticality);
public record CategoryData(string Name, bool Active);
public record FeatureEvent(long Id, string Type, string EntityType, int EntityId, int? PerimeterId, DateTime At);
public record EventsPage(List<FeatureEvent> Events, long Next, bool Gap);
public record CitedRef(string Type, int Id);
/// <summary>TRI-13: triage settings, as the Admin set them.</summary>
public record TriageSettingsData(int Neighbours, int MinVoters, int MinSharePercent, int CorrelationWindowMinutes, int OutageThreshold,
    double CorrelationMinSimilarity, bool SuggestCategory, bool SuggestService, bool SuggestGroup, bool SuggestImpact, bool SuggestOutage);
/// <param name="RequestId">Assisted drafting draft: the request it answers (RED-04).</param>
public record ProposalInput(string Feature, string TargetType, int TargetId, string Field, string After, string Reasons,
    IReadOnlyList<CitedRef> Cited, double? Confidence, int? RequestId = null);
/// <summary>CMA-01: an Assisted CMDB analysis, as the API hands it over; <c>ConfigurationItemIds</c> null: the whole perimeter.</summary>
public record AnalysisData(int Id, int PerimeterId, List<string> Tasks, List<int>? ConfigurationItemIds, string Status, int ItemCount);
public record AnalysisReport(string Status, string? Reason = null, int? ProposalCount = null, int? RejectedCount = null);
public record CiRelationRead(int SourceId, int TargetId, string? Type);
/// <summary>A CI in the public view, fields useful to the Assisted CMDB (CMA-07) and those it declares to the pseudonymiser.</summary>
public record CiRecord(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status, string? CiType,
    string? Environment, string? OperatingSystem, string? Vendor, string? Model, string? SerialNumber, string? IpAddress, string? MacAddress,
    string? OwnerId, List<CiRelationRead>? Outgoing, List<CiRelationRead>? Incoming, string? Criticality = null);
/// <summary>CMA-12: Assisted CMDB settings: tasks offered, pairs at most per request, staging area assistance.</summary>
public record CmdbSettingsData(List<string>? Tasks, int PairsPerRequest, bool StagingHelp);
/// <summary>CMA-04: naming convention of a CI type, maintained by the managers.</summary>
public record NamingRule(string CiType, string Description, List<string>? Examples);

/// <summary>RED-05, RED-13: bounds of the comments sent.</summary>
public record DraftingLimits(int Comments = 20, int CommentChars = 1000, int CommentsChars = 8000);
/// <summary>RED-04: an open draft request, as the API hands it over, with the organisation's time zone (RED-05).</summary>
public record DraftingRequestData(int Id, string Task, string TargetType, int TargetId, int PerimeterId, string? PerimeterName, string Status,
    DateTime RequestedAt, string? TimeZone, DraftingLimits? Limits);
public record DraftingReport(string Status, string? Reason = null, int? DiscardedSchema = null, int? DiscardedFacts = null);
/// <summary>RED-13: tasks the Admin offers.</summary>
public record DraftingSettingsData(List<string>? Tasks);
/// <summary>An incident in the public view, fields useful to assisted drafting (RED-05).</summary>
public record DraftIncident(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status, string? Impact,
    string? Category, string? AffectedService, bool IsMajor, string? Resolution, string? ResolutionCode, int? ParentId, string? OwnerId,
    string? OwnerDisplayName, string? CallerId, string? CallerDisplayName, string? CreatedBy, string? CreatedByDisplayName, DateTime CreatedAt);
public record DraftProblem(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status);
public record DraftLink(string Type, int Id, string? Reference, string? Title, string? Status);
/// <summary>A source record read with the requester's rights (RED-03): an incident and its visible children, or a problem; their links.</summary>
public record DraftRecord(DraftIncident? Incident, DraftProblem? Problem, List<int>? ChildIds, List<DraftLink>? Links);
public record DraftComment(int Id, string Visibility, string Body, string? Author, string? AuthorDisplayName, DateTime CreatedAt);
public record DraftComments(List<DraftComment> Comments);
public record DraftAccounts(List<string>? Accounts);
public record DraftHistoryEntry(long Id, string Action, string? Field, string? OldValue, string? NewValue, string? Author, string? AuthorDisplayName,
    DateTime At);

/// <summary>
/// Client of the API's internal port (<c>Api:Url</c>, <c>http://api:8081</c>), with the container's token
/// (OPT-10). The token is never logged. An unexpected response throws an exception, which the event
/// loop logs before retrying.
/// </summary>
public class ApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient http;

    public ApiClient(HttpClient http, IConfiguration config)
    {
        this.http = http;
        var url = config["Api:Url"]?.Trim().TrimEnd('/');
        Configured = !string.IsNullOrEmpty(url) && Uri.TryCreate(url + "/", UriKind.Absolute, out _);
        if (Configured) http.BaseAddress = new Uri(url + "/");
        var token = config["Features:Token"];
        if (!string.IsNullOrEmpty(token)) http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary><c>Api:Url</c> given: without it, the container reads nothing and proposes nothing.</summary>
    public bool Configured { get; }

    /// <summary>OPT-12: a page of the feed; null if the API refuses it (403: no enabled feature reads it).</summary>
    public async Task<EventsPage?> EventsAsync(long after, int limit, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/events?after={after}&limit={limit}", ct);
        if (res.StatusCode == HttpStatusCode.Forbidden) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<EventsPage>(Json, ct);
    }

    /// <summary>An incident and its linked CIs; null if it no longer exists.</summary>
    public async Task<IncidentRead?> IncidentAsync(int id, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/incidents/{id}", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<IncidentRead>(Json, ct);
    }

    public async Task<SimilarResult> SimilarAsync(SimilarQuery query, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("internal/search/similar", query, Json, ct);
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<SimilarResult>(Json, ct))!;
    }

    public async Task<List<CiData>> ConfigurationItemsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        ids.Count == 0 ? [] : (await http.GetFromJsonAsync<List<CiData>>($"internal/configuration-items?ids={string.Join(',', ids)}", Json, ct))!;

    public async Task<List<ServiceData>> ServicesAsync(CancellationToken ct) =>
        (await http.GetFromJsonAsync<List<ServiceData>>("internal/services", Json, ct))!;

    public async Task<List<CategoryData>> CategoriesAsync(string practice, CancellationToken ct) =>
        (await http.GetFromJsonAsync<List<CategoryData>>($"internal/categories?practice={practice}", Json, ct))!;

    /// <summary>TRI-13: settings of a feature; null if the API serves none (older version, 403, 404).</summary>
    public async Task<TriageSettingsData?> TriageSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/features/assisted-ticket-triage/settings", ct);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<TriageSettingsData>(Json, ct);
    }

    /// <summary>CMA-12: Assisted CMDB settings; null if the API serves none (older version, 403, 404).</summary>
    public async Task<CmdbSettingsData?> CmdbSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/features/assisted-cmdb/settings", ct);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<CmdbSettingsData>(Json, ct);
    }

    /// <summary>
    /// OPT-23: language model settings, key included; null if the API refuses them (403: no feature that
    /// uses them is enabled). Read again on each call to the model, never written.
    /// </summary>
    public async Task<LanguageModel.LanguageModelSettingsData?> LanguageModelSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/language-model", ct);
        if (res.StatusCode == HttpStatusCode.Forbidden) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<LanguageModel.LanguageModelSettingsData>(Json, ct);
    }

    /// <summary>OPT-27: trace of a call to the model; false if the API refuses it (feature switched off, field out of bounds).</summary>
    public async Task<bool> TraceLanguageModelCallAsync(LanguageModel.LanguageModelCall call, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("internal/language-model/calls", call, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>CMA-01: an analysis announced by the feed; null if it no longer exists.</summary>
    public async Task<AnalysisData?> AnalysisAsync(int id, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/assisted-cmdb/analyses/{id}", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<AnalysisData>(Json, ct);
    }

    /// <summary>CMA-01: report of an analysis; false if the API refuses it (analysis finished in the meantime).</summary>
    public async Task<bool> ReportAnalysisAsync(int id, AnalysisReport report, CancellationToken ct)
    {
        using var res = await http.PutAsJsonAsync($"internal/assisted-cmdb/analyses/{id}", report, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>CMA-01: a page of the CIs of a perimeter (retired ones excluded), after the given identifier.</summary>
    public async Task<List<CiRecord>> PerimeterItemsAsync(int perimeter, int after, CancellationToken ct) =>
        (await http.GetFromJsonAsync<List<CiRecord>>($"internal/configuration-items?perimeter={perimeter}&after={after}", Json, ct))!;

    /// <summary>Designated CIs, in the full view (50 per call at most).</summary>
    public async Task<List<CiRecord>> CiRecordsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        ids.Count == 0 ? [] : (await http.GetFromJsonAsync<List<CiRecord>>($"internal/configuration-items?ids={string.Join(',', ids)}", Json, ct))!;

    /// <summary>CMA-04: naming conventions; none if the API serves none (404).</summary>
    public async Task<List<NamingRule>> NamingAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/assisted-cmdb/naming", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return [];
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<List<NamingRule>>(Json, ct) ?? [];
    }

    /// <summary>
    /// CMA-06: pairs of the perimeter whose merge was rejected, identifiers in ascending order. Without them, the analysis
    /// fails: a rejected pair is never submitted to the model again.
    /// </summary>
    public async Task<HashSet<(int, int)>> DeclinedPairsAsync(int perimeter, CancellationToken ct) =>
        ((await http.GetFromJsonAsync<List<int[]>>($"internal/assisted-cmdb/declined-pairs?perimeter={perimeter}", Json, ct)) ?? [])
            .Where(p => p.Length == 2).Select(p => (Math.Min(p[0], p[1]), Math.Max(p[0], p[1]))).ToHashSet();

    /// <summary>CMA-08: a finished discovery task and the assets it leaves unreconciled in the staging area; null if it has disappeared.</summary>
    public async Task<AssistedCmdb.StagingRead?> StagingAsync(int job, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/discovery/staging?job={job}", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<AssistedCmdb.StagingRead>(Json, ct);
    }

    /// <summary>TRI-06: a page of the open incidents, with their linked CIs.</summary>
    public async Task<OpenPage> OpenIncidentsAsync(int after, CancellationToken ct) =>
        (await http.GetFromJsonAsync<OpenPage>($"internal/incidents/open?after={after}&limit=500", Json, ct))!;

    /// <summary>TRI-07: report of a probable outage, formed, changed or broken up.</summary>
    public async Task<bool> SignalOutageAsync(OutageSignal signal, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("internal/outages", signal, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>RED-04: a draft request announced by the feed; null if it no longer exists or is no longer open (404, 409).</summary>
    public async Task<DraftingRequestData?> DraftingRequestAsync(int id, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/assisted-drafting/requests/{id}", ct);
        if (res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Conflict) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<DraftingRequestData>(Json, ct);
    }

    /// <summary>RED-04: report of a request; false if the API refuses it (request finished in the meantime).</summary>
    public async Task<bool> ReportDraftingAsync(int id, DraftingReport report, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync($"internal/assisted-drafting/requests/{id}", report, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>RED-13: assisted drafting settings; null if the API serves none.</summary>
    public async Task<DraftingSettingsData?> DraftingSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/features/assisted-drafting/settings", ct);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<DraftingSettingsData>(Json, ct);
    }

    /// <summary>
    /// RED-03: a source of the request, read with the requester's rights; null if it is invisible to them or has disappeared (404).
    /// <paramref name="part"/>: empty (the record), <c>comments</c> or <c>history</c>.
    /// </summary>
    private async Task<T?> SourceAsync<T>(int request, string type, int id, string part, CancellationToken ct) where T : class
    {
        using var res = await http.GetAsync($"internal/assisted-drafting/requests/{request}/records/{type}/{id}{(part.Length > 0 ? "/" + part : "")}", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    public Task<DraftRecord?> DraftRecordAsync(int request, string type, int id, CancellationToken ct) =>
        SourceAsync<DraftRecord>(request, type, id, "", ct);

    public async Task<List<DraftComment>> DraftCommentsAsync(int request, string type, int id, CancellationToken ct) =>
        (await SourceAsync<DraftComments>(request, type, id, "comments", ct))?.Comments ?? [];

    public async Task<List<DraftHistoryEntry>> DraftHistoryAsync(int request, string type, int id, CancellationToken ct) =>
        await SourceAsync<List<DraftHistoryEntry>>(request, type, id, "history", ct) ?? [];

    /// <summary>
    /// RED-08: among these <c>firstname.lastname</c> names, those that are directory accounts; null if the API cannot
    /// tell (directory unreachable, 503; request finished, 409).
    /// </summary>
    public async Task<List<string>?> DraftAccountsAsync(int request, IReadOnlyCollection<string> names, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync($"internal/assisted-drafting/requests/{request}/accounts", new { names }, Json, ct);
        if (!res.IsSuccessStatusCode) return null;
        return (await res.Content.ReadFromJsonAsync<DraftAccounts>(Json, ct))?.Accounts ?? [];
    }

    /// <summary>OPT-14: delivery of a proposal; false if the API refuses it (field, value, target, feature switched off).</summary>
    public async Task<bool> ProposeAsync(ProposalInput proposal, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("internal/proposals", proposal, Json, ct);
        return res.IsSuccessStatusCode;
    }
}
