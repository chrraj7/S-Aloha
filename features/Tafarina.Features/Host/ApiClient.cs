using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tafarina.Features.Host;

// Vues de l'API publique lues sur le port interne (OPT-13, ADR-0016) : seuls les champs dont le
// conteneur se sert ; les autres sont ignorés à la lecture.
public record IncidentData(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status,
    string? Category, int? ServiceId, string? Impact, string? OwnerType, string? OwnerId, string? OwnerDisplayName,
    DateTime CreatedAt = default);
public record IncidentRead(IncidentData Incident, List<int> ConfigurationItemIds);
public record OpenPage(List<IncidentRead> Items, int? Next);
/// <summary>TRI-07 : groupe signalé à l'API ; <c>Closed</c> : il s'est défait.</summary>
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
/// <summary>TRI-13 : réglages du tri, tels que l'Admin les a fixés.</summary>
public record TriageSettingsData(int Neighbours, int MinVoters, int MinSharePercent, int CorrelationWindowMinutes, int OutageThreshold,
    double CorrelationMinSimilarity, bool SuggestCategory, bool SuggestService, bool SuggestGroup, bool SuggestImpact, bool SuggestOutage);
/// <param name="RequestId">Brouillon de la rédaction assistée : la demande à laquelle il répond (RED-04).</param>
public record ProposalInput(string Feature, string TargetType, int TargetId, string Field, string After, string Reasons,
    IReadOnlyList<CitedRef> Cited, double? Confidence, int? RequestId = null);
/// <summary>CMA-01 : une analyse de la CMDB assistée, telle que l'API la remet ; <c>ConfigurationItemIds</c> null : tout le périmètre.</summary>
public record AnalysisData(int Id, int PerimeterId, List<string> Tasks, List<int>? ConfigurationItemIds, string Status, int ItemCount);
public record AnalysisReport(string Status, string? Reason = null, int? ProposalCount = null, int? RejectedCount = null);
public record CiRelationRead(int SourceId, int TargetId, string? Type);
/// <summary>Un CI dans la vue publique, champs utiles à la CMDB assistée (CMA-07) et ceux qu'elle déclare au pseudonymiseur.</summary>
public record CiRecord(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status, string? CiType,
    string? Environment, string? OperatingSystem, string? Vendor, string? Model, string? SerialNumber, string? IpAddress, string? MacAddress,
    string? OwnerId, List<CiRelationRead>? Outgoing, List<CiRelationRead>? Incoming, string? Criticality = null);
/// <summary>CMA-12 : réglages de la CMDB assistée : tâches proposées, paires au plus par requête, aide au sas.</summary>
public record CmdbSettingsData(List<string>? Tasks, int PairsPerRequest, bool StagingHelp);
/// <summary>CMA-04 : convention de nommage d'un type de CI, tenue par les gestionnaires.</summary>
public record NamingRule(string CiType, string Description, List<string>? Examples);

/// <summary>RED-05, RED-13 : bornes des commentaires envoyés.</summary>
public record DraftingLimits(int Comments = 20, int CommentChars = 1000, int CommentsChars = 8000);
/// <summary>RED-04 : une demande de brouillon ouverte, telle que l'API la remet, avec le fuseau de l'organisation (RED-05).</summary>
public record DraftingRequestData(int Id, string Task, string TargetType, int TargetId, int PerimeterId, string? PerimeterName, string Status,
    DateTime RequestedAt, string? TimeZone, DraftingLimits? Limits);
public record DraftingReport(string Status, string? Reason = null, int? DiscardedSchema = null, int? DiscardedFacts = null);
/// <summary>RED-13 : tâches que l'Admin propose.</summary>
public record DraftingSettingsData(List<string>? Tasks);
/// <summary>Un incident dans la vue publique, champs utiles à la rédaction assistée (RED-05).</summary>
public record DraftIncident(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status, string? Impact,
    string? Category, string? AffectedService, bool IsMajor, string? Resolution, string? ResolutionCode, int? ParentId, string? OwnerId,
    string? OwnerDisplayName, string? CallerId, string? CallerDisplayName, string? CreatedBy, string? CreatedByDisplayName, DateTime CreatedAt);
public record DraftProblem(int Id, int PerimeterId, string? Reference, string? Title, string? Description, string? Status);
public record DraftLink(string Type, int Id, string? Reference, string? Title, string? Status);
/// <summary>Une fiche source lue avec les droits du demandeur (RED-03) : un incident et ses enfants visibles, ou un problème ; leurs liens.</summary>
public record DraftRecord(DraftIncident? Incident, DraftProblem? Problem, List<int>? ChildIds, List<DraftLink>? Links);
public record DraftComment(int Id, string Visibility, string Body, string? Author, string? AuthorDisplayName, DateTime CreatedAt);
public record DraftComments(List<DraftComment> Comments);
public record DraftAccounts(List<string>? Accounts);
public record DraftHistoryEntry(long Id, string Action, string? Field, string? OldValue, string? NewValue, string? Author, string? AuthorDisplayName,
    DateTime At);
/// <summary>Une fiche qu'un brouillon de la continuité peut citer (SCM-50).</summary>
public record DraftCitable(string Reference, string Type, int Id);
/// <summary>
/// SCM-50, SCM-51 : les sources d'un brouillon sur un exercice, dressées par l'API avec les droits du demandeur : le texte,
/// les personnes et les composants à pseudonymiser (OPT-24), les fiches citables.
/// </summary>
public record ExerciseDraftData(string? Text, List<string>? People, List<string>? Hosts, List<DraftCitable>? Records, string? TimeZone);

/// <summary>
/// Client du port interne de l'API (<c>Api:Url</c>, <c>http://api:8081</c>), avec le jeton du conteneur
/// (OPT-10). Le jeton n'est jamais journalisé. Une réponse inattendue lève une exception, que la boucle
/// d'événements journalise avant de réessayer.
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

    /// <summary><c>Api:Url</c> donnée : sans elle, le conteneur ne lit rien et ne propose rien.</summary>
    public bool Configured { get; }

    /// <summary>OPT-12 : une page du fil ; null si l'API le refuse (403 : aucune fonctionnalité activée ne le lit).</summary>
    public async Task<EventsPage?> EventsAsync(long after, int limit, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/events?after={after}&limit={limit}", ct);
        if (res.StatusCode == HttpStatusCode.Forbidden) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<EventsPage>(Json, ct);
    }

    /// <summary>Un incident et ses CI reliés ; null s'il n'existe plus.</summary>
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

    /// <summary>TRI-13 : réglages d'une fonctionnalité ; null si l'API n'en sert pas (ancienne version, 403, 404).</summary>
    public async Task<TriageSettingsData?> TriageSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/features/assisted-ticket-triage/settings", ct);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<TriageSettingsData>(Json, ct);
    }

    /// <summary>CMA-12 : réglages de la CMDB assistée ; null si l'API n'en sert pas (ancienne version, 403, 404).</summary>
    public async Task<CmdbSettingsData?> CmdbSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/features/assisted-cmdb/settings", ct);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<CmdbSettingsData>(Json, ct);
    }

    /// <summary>
    /// OPT-23 : réglages du modèle de langage, clé comprise ; null si l'API les refuse (403 : aucune fonctionnalité qui
    /// s'en sert n'est activée). Relus à chaque appel du modèle, jamais écrits.
    /// </summary>
    public async Task<LanguageModel.LanguageModelSettingsData?> LanguageModelSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/language-model", ct);
        if (res.StatusCode == HttpStatusCode.Forbidden) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<LanguageModel.LanguageModelSettingsData>(Json, ct);
    }

    /// <summary>OPT-27 : trace d'un appel au modèle ; faux si l'API la refuse (fonctionnalité coupée, champ hors bornes).</summary>
    public async Task<bool> TraceLanguageModelCallAsync(LanguageModel.LanguageModelCall call, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("internal/language-model/calls", call, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>CMA-01 : une analyse annoncée par le fil ; null si elle n'existe plus.</summary>
    public async Task<AnalysisData?> AnalysisAsync(int id, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/assisted-cmdb/analyses/{id}", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<AnalysisData>(Json, ct);
    }

    /// <summary>CMA-01 : compte rendu d'une analyse ; faux si l'API le refuse (analyse finie entre-temps).</summary>
    public async Task<bool> ReportAnalysisAsync(int id, AnalysisReport report, CancellationToken ct)
    {
        using var res = await http.PutAsJsonAsync($"internal/assisted-cmdb/analyses/{id}", report, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>CMA-01 : une page des CI d'un périmètre (hors retirés), après l'identifiant donné.</summary>
    public async Task<List<CiRecord>> PerimeterItemsAsync(int perimeter, int after, CancellationToken ct) =>
        (await http.GetFromJsonAsync<List<CiRecord>>($"internal/configuration-items?perimeter={perimeter}&after={after}", Json, ct))!;

    /// <summary>Des CI désignés, dans la vue complète (50 par appel au plus).</summary>
    public async Task<List<CiRecord>> CiRecordsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        ids.Count == 0 ? [] : (await http.GetFromJsonAsync<List<CiRecord>>($"internal/configuration-items?ids={string.Join(',', ids)}", Json, ct))!;

    /// <summary>CMA-04 : conventions de nommage ; aucune si l'API n'en sert pas (404).</summary>
    public async Task<List<NamingRule>> NamingAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/assisted-cmdb/naming", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return [];
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<List<NamingRule>>(Json, ct) ?? [];
    }

    /// <summary>
    /// CMA-06 : paires du périmètre dont la fusion a été rejetée, identifiants dans l'ordre croissant. Sans elles, l'analyse
    /// échoue : une paire rejetée n'est plus jamais soumise au modèle.
    /// </summary>
    public async Task<HashSet<(int, int)>> DeclinedPairsAsync(int perimeter, CancellationToken ct) =>
        ((await http.GetFromJsonAsync<List<int[]>>($"internal/assisted-cmdb/declined-pairs?perimeter={perimeter}", Json, ct)) ?? [])
            .Where(p => p.Length == 2).Select(p => (Math.Min(p[0], p[1]), Math.Max(p[0], p[1]))).ToHashSet();

    /// <summary>CMA-08 : une tâche de découverte finie et les actifs qu'elle laisse au sas sans rapprochement ; null si elle a disparu.</summary>
    public async Task<AssistedCmdb.StagingRead?> StagingAsync(int job, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/discovery/staging?job={job}", ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<AssistedCmdb.StagingRead>(Json, ct);
    }

    /// <summary>TRI-06 : une page des incidents ouverts, avec leurs CI reliés.</summary>
    public async Task<OpenPage> OpenIncidentsAsync(int after, CancellationToken ct) =>
        (await http.GetFromJsonAsync<OpenPage>($"internal/incidents/open?after={after}&limit=500", Json, ct))!;

    /// <summary>TRI-07 : signalement d'une panne probable, formée, changée ou défaite.</summary>
    public async Task<bool> SignalOutageAsync(OutageSignal signal, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("internal/outages", signal, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>RED-04 : une demande de brouillon annoncée par le fil ; null si elle n'existe plus ou n'est plus ouverte (404, 409).</summary>
    public async Task<DraftingRequestData?> DraftingRequestAsync(int id, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/assisted-drafting/requests/{id}", ct);
        if (res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Conflict) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<DraftingRequestData>(Json, ct);
    }

    /// <summary>RED-04 : compte rendu d'une demande ; faux si l'API le refuse (demande finie entre-temps).</summary>
    public async Task<bool> ReportDraftingAsync(int id, DraftingReport report, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync($"internal/assisted-drafting/requests/{id}", report, Json, ct);
        return res.IsSuccessStatusCode;
    }

    /// <summary>RED-13 : réglages de la rédaction assistée ; null si l'API n'en sert pas.</summary>
    public async Task<DraftingSettingsData?> DraftingSettingsAsync(CancellationToken ct)
    {
        using var res = await http.GetAsync("internal/features/assisted-drafting/settings", ct);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<DraftingSettingsData>(Json, ct);
    }

    /// <summary>
    /// RED-03 : une source de la demande, lue avec les droits du demandeur ; null si elle lui est invisible ou a disparu (404).
    /// <paramref name="part"/> : vide (la fiche), <c>comments</c> ou <c>history</c>.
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
    /// SCM-50 : les sources d'une demande sur un exercice ; null si l'exercice est hors des périmètres du demandeur (404) ou
    /// n'est plus dans l'état que la tâche demande (409).
    /// </summary>
    public async Task<ExerciseDraftData?> DraftExerciseAsync(int request, CancellationToken ct)
    {
        using var res = await http.GetAsync($"internal/assisted-drafting/requests/{request}/exercise", ct);
        if (res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Conflict) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<ExerciseDraftData>(Json, ct);
    }

    /// <summary>
    /// RED-08 : parmi ces noms de forme <c>prenom.nom</c>, ceux qui sont des comptes de l'annuaire ; null si l'API ne peut pas
    /// le dire (annuaire injoignable, 503 ; demande finie, 409).
    /// </summary>
    public async Task<List<string>?> DraftAccountsAsync(int request, IReadOnlyCollection<string> names, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync($"internal/assisted-drafting/requests/{request}/accounts", new { names }, Json, ct);
        if (!res.IsSuccessStatusCode) return null;
        return (await res.Content.ReadFromJsonAsync<DraftAccounts>(Json, ct))?.Accounts ?? [];
    }

    /// <summary>OPT-14 : dépôt d'une proposition ; faux si l'API la refuse (champ, valeur, cible, fonctionnalité coupée).</summary>
    public async Task<bool> ProposeAsync(ProposalInput proposal, CancellationToken ct)
    {
        using var res = await http.PostAsJsonAsync("internal/proposals", proposal, Json, ct);
        return res.IsSuccessStatusCode;
    }
}
