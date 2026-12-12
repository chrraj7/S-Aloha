using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace SAloha.Mcp;

/// <summary>
/// MCP-05 : les outils du serveur, tous en lecture (six, plus <c>service_map</c> de la cartographie, CAR-21) ; aucun outil d'écriture n'est déclaré. Chacun appelle les
/// routes publiques de l'API avec le jeton de l'utilisateur (MCP-02), donc avec sa portée (MCP-06) : un enregistrement
/// hors de ses périmètres est « introuvable ». Chaque appel laisse une ligne au journal (MCP-09).
/// </summary>
[McpServerToolType]
public sealed partial class ReadTools(PublicApi api, IOptions<McpLimits> options, IHttpContextAccessor context, ILogger<ReadTools> logger)
{
    /// <summary>Clé du tri assisté des tickets dans le catalogue de l'API.</summary>
    public const string AssistedTriage = "assisted-ticket-triage";

    private sealed record Kind(string Code, string Type, string Path, string Label);

    /// <summary>Types désignés par une référence XXX-AAAA-NNNN (<c>ItemLinks.Kinds</c> de l'API) et leur registre public.</summary>
    private static readonly Kind[] Kinds =
    [
        new("INC", "incident", "incidents", "an incident"), new("REQ", "request", "requests", "a request"),
        new("PRB", "problem", "problems", "a problem"), new("CHG", "change", "changes", "a change"),
        new("CI", "ci", "configuration-items", "a CI"), new("SVC", "service", "services", "a service"),
        new("SLA", "agreement", "agreements", "a service level agreement"), new("KB", "article", "knowledge", "an article"),
        new("AMI", "improvement", "improvements", "an improvement"), new("EVA", "assessment", "assessments", "an assessment"),
        new("PRJ", "project", "projects", "a project"), new("DRG", "notification", "regulatory-notifications", "a regulatory notification"),
    ];

    /// <summary>Sections personnelles de la console (« Mon travail ») ; le bloc de pilotage n'en fait pas partie.</summary>
    private static readonly string[] MyWork =
    [
        "myAssignments", "mySlaIncidents", "myIncidentFollowUps", "myChangeFollowUps", "myProblems", "myActions",
        "myProjectAlerts", "myUnhelpfulArticles", "myFollowUpChecks", "myCisToVerify", "myRestorationTestsDue",
    ];

    [GeneratedRegex(@"^([A-Z]{2,3})-\d{4}-\d{1,6}$")]
    private static partial Regex ReferencePattern();

    private McpLimits Limits => options.Value;

    private sealed record Answer(string Outcome, int Count, CallToolResult Result);

    [McpServerTool(Name = "search", Title = "Search S-Aloha", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Free search in S-Aloha: published articles of the knowledge base, problems and known errors, resolved "
        + "incidents. Returns for each result its reference, its type, its status and an excerpt.")]
    public Task<CallToolResult> Search(
        [Description("Text searched for, in plain language (symptom, error message, application name…)")] string query,
        [Description("Types to search, separated by commas, among article, problem, incident; all by default")] string? types = null,
        [Description("Number of results, 10 by default")] int limit = 10,
        CancellationToken ct = default) => RunAsync("search", async shaper =>
        {
            var text = (query ?? "").Trim();
            if (text.Length == 0) return Fail("invalid", "Search text required.");
            if (text.Length > Limits.MaxTextLength) text = text[..Limits.MaxTextLength];
            var path = $"api/search?q={Uri.EscapeDataString(text)}&limit={Clamp(limit, 10)}"
                       + (string.IsNullOrWhiteSpace(types) ? "" : $"&types={Uri.EscapeDataString(types.Trim())}");
            var found = await api.GetAsync(path, ct);
            if (!found.Ok) return FromStatus(found, "the search");
            var results = shaper.Shape(found.Body) as JsonArray ?? [];
            return Done(new JsonObject { ["results"] = results }, shaper, results.Count);
        }, ct);

    [McpServerTool(Name = "get_record", Title = "Read a record", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("An S-Aloha record by its reference (INC-2026-0012, REQ-…, PRB-…, CHG-…, CI-…, SVC-…, SLA-…, KB-…, AMI-…, EVA-…, "
        + "PRJ-…, DRG-…): the view the interface shows the user, with its links and its comments.")]
    public Task<CallToolResult> GetRecord(
        [Description("Reference of the record, for example INC-2026-0012")] string reference,
        CancellationToken ct = default) => RunAsync("get_record", async shaper =>
        {
            var (kind, item, failure) = await ResolveAsync(reference, null, ct);
            if (failure is not null) return failure;
            var id = IdOf(item!);
            var record = await api.GetAsync($"api/{kind!.Path}/{id}", ct);
            if (!record.Ok) return FromStatus(record, Reference(item!));
            var links = await api.GetAsync($"api/links?type={kind.Type}&id={id}", ct);
            var comments = await api.GetAsync($"api/comments?type={kind.Type}&id={id}", ct);
            return Done(new JsonObject
            {
                ["type"] = kind.Type,
                ["record"] = shaper.Shape(record.Body),
                ["links"] = links.Ok ? shaper.Shape(links.Body) : new JsonArray(),
                ["comments"] = comments.Ok ? shaper.Shape(comments.Body?["comments"]) ?? new JsonArray() : new JsonArray(),
            }, shaper, 1);
        }, ct);

    [McpServerTool(Name = "similar_cases", Title = "Similar cases", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Cases similar to an incident, a problem or an article: resolved incidents, problems and published articles closest "
        + "to its title and its description.")]
    public Task<CallToolResult> SimilarCases(
        [Description("Reference of the incident, problem or article, for example INC-2026-0012")] string reference,
        [Description("Number of results, 5 by default")] int limit = 5,
        CancellationToken ct = default) => RunAsync("similar_cases", async shaper =>
        {
            var (kind, item, failure) = await ResolveAsync(reference, ["incident", "problem", "article"], ct);
            if (failure is not null) return failure;
            var found = await api.GetAsync($"api/search/similar?type={kind!.Type}&id={IdOf(item!)}&limit={Clamp(limit, 5)}", ct);
            if (!found.Ok) return FromStatus(found, Reference(item!));
            var results = shaper.Shape(found.Body) as JsonArray ?? [];
            return Done(new JsonObject { ["reference"] = Reference(item!), ["results"] = results }, shaper, results.Count);
        }, ct);

    [McpServerTool(Name = "my_work", Title = "My work", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("“My work” from the S-Aloha console for the user: what is assigned to them or to one of their groups "
        + "(incidents, requests, problems, changes, actions, projects), the threatened deadlines and the reminders.")]
    public Task<CallToolResult> MyWorkTool(CancellationToken ct = default) => RunAsync("my_work", async shaper =>
    {
        var console = await api.GetAsync("api/console", ct);
        if (!console.Ok) return FromStatus(console, "the console");
        var work = new JsonObject();
        var count = 0;
        foreach (var section in MyWork)
        {
            if (console.Body?[section] is not JsonArray items) continue;
            var shaped = (JsonArray)shaper.Shape(items)!;
            work[section] = shaped;
            count += shaped.Count;
        }
        return Done(work, shaper, count);
    }, ct);

    [McpServerTool(Name = "ci_impact", Title = "Impact of a CI", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Impact of a configuration item (CI): what depends on it through relationships (downstream) and what it depends on "
        + "(upstream), the services affected, the open incidents and changes linked to it.")]
    public Task<CallToolResult> CiImpact(
        [Description("Reference of the CI, for example CI-2026-0042")] string reference,
        CancellationToken ct = default) => RunAsync("ci_impact", async shaper =>
        {
            var (_, item, failure) = await ResolveAsync(reference, ["ci"], ct);
            if (failure is not null) return failure;
            var impact = await api.GetAsync($"api/configuration-items/{IdOf(item!)}/impact", ct);
            if (!impact.Ok) return FromStatus(impact, Reference(item!));
            var ci = new JsonObject();
            foreach (var key in new[] { "id", "reference", "title", "status", "ciType", "environment", "criticality" })
                if (item![key] is { } value) ci[key] = value.DeepClone();
            var shaped = new JsonObject { ["ci"] = shaper.Shape(ci) };
            var count = 0;
            foreach (var key in new[] { "downstream", "upstream", "services", "openIncidents", "openChanges" })
            {
                var list = shaper.Shape(impact.Body?[key]) as JsonArray ?? [];
                shaped[key] = list;
                if (key is "downstream" or "openIncidents" or "openChanges") count += list.Count;
            }
            return Done(shaped, shaper, count);
        }, ct);

    [McpServerTool(Name = "service_map", Title = "Map of a service or a CI", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Map of the CMDB (service mapping, F19): for a service, everything it depends on, in three tiers (Tier 2 Business, "
        + "Tier 1 Applications and data, Tier 0 Infrastructure and technical components), its continuity gaps (RTO, RPO) and "
        + "its rebuild order in waves, with the estimated duration; for a CI, what surrounds it, upstream and downstream.")]
    public Task<CallToolResult> ServiceMap(
        [Description("Reference of a service (SVC-2026-0002) or a CI (CI-2026-0042)")] string reference,
        CancellationToken ct = default) => RunAsync("service_map", async shaper =>
        {
            var (kind, item, failure) = await ResolveAsync(reference, ["service", "ci"], ct);
            if (failure is not null) return failure;
            var id = IdOf(item!);
            var service = kind!.Type == "service";
            var map = await api.GetAsync(service ? $"api/services/{id}/map" : $"api/configuration-items/{id}/map?depth=2", ct);
            if (!map.Ok) return FromStatus(map, Reference(item!));
            var shaped = new JsonObject
            {
                ["reference"] = Reference(item!), ["type"] = kind.Type,
                ["nodes"] = shaper.Shape(map.Body?["nodes"]) ?? new JsonArray(),
                ["edges"] = shaper.Shape(map.Body?["edges"]) ?? new JsonArray(),
            };
            if (service)
            {
                shaped["coherence"] = shaper.Shape(map.Body?["coherence"]) ?? new JsonArray();
                var plan = await api.GetAsync($"api/services/{id}/reconstruction", ct);
                if (!plan.Ok) return FromStatus(plan, Reference(item!));
                var reconstruction = new JsonObject();
                foreach (var key in new[] { "estimatedHours", "rtoHours", "exceedsRto", "criticalPath", "waves" })
                    reconstruction[key] = shaper.Shape(plan.Body?[key]?.DeepClone());
                // MCP-07 : ces listes portent « référence titre » en chaînes nues, que le Shaper laisse telles quelles ; chaque
                // nom passe dans un objet pour être marqué comme saisi, comme les titres des vagues.
                foreach (var key in new[] { "missingDurations", "cycle" })
                    reconstruction[key] = shaper.Shape(plan.Body?[key] is JsonArray names
                        ? new JsonArray(names.Select(n => (JsonNode)new JsonObject { ["name"] = n?.DeepClone() }).ToArray())
                        : null) ?? new JsonArray();
                shaped["reconstruction"] = reconstruction;
            }
            return Done(shaped, shaper, (shaped["nodes"] as JsonArray)?.Count ?? 0);
        }, ct);

    [McpServerTool(Name = "triage_suggestions", Title = "Assisted triage proposals", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Proposals of assisted ticket triage on an incident (category, service, group, impact, with their reasons) and "
        + "the probable outage it shares with other open incidents. Nothing if assisted triage is not switched on.")]
    public Task<CallToolResult> TriageSuggestions(
        [Description("Reference of the incident, for example INC-2026-0012")] string reference,
        CancellationToken ct = default) => RunAsync("triage_suggestions", async shaper =>
        {
            var (_, item, failure) = await ResolveAsync(reference, ["incident"], ct);
            if (failure is not null) return failure;
            var id = IdOf(item!);
            // L'incident est visible : un 404 ici veut dire que le tri assisté est coupé (OPT-04).
            var triage = await api.GetAsync($"api/incidents/{id}/triage", ct);
            if (triage.Status == HttpStatusCode.NotFound)
                return Done(new JsonObject
                {
                    ["reference"] = Reference(item!), ["enabled"] = false,
                    ["message"] = "Assisted ticket triage is not switched on in S-Aloha.",
                }, shaper, 0);
            if (!triage.Ok) return FromStatus(triage, Reference(item!));
            var proposals = await api.GetAsync($"api/incidents/{id}/proposals", ct);
            if (!proposals.Ok) return FromStatus(proposals, Reference(item!));
            var mine = new JsonArray((proposals.Body as JsonArray ?? []).OfType<JsonObject>()
                .Where(p => Text(p["feature"]) == AssistedTriage).Select(p => (JsonNode)p.DeepClone()).ToArray());
            var shaped = shaper.Shape(mine) as JsonArray ?? [];
            return Done(new JsonObject
            {
                ["reference"] = Reference(item!), ["enabled"] = true, ["proposals"] = shaped,
                ["outage"] = shaper.Shape(triage.Body?["outage"]),
            }, shaper, shaped.Count);
        }, ct);

    /// <summary>
    /// Une fiche désignée par sa référence, cherchée dans le registre public de son type avec la portée de l'utilisateur ;
    /// hors de ses périmètres, elle n'y est pas : « introuvable » (MCP-06).
    /// </summary>
    private async Task<(Kind? Kind, JsonObject? Item, Answer? Failure)> ResolveAsync(string reference, string[]? only, CancellationToken ct)
    {
        var wanted = (reference ?? "").Trim().ToUpperInvariant();
        var match = ReferencePattern().Match(wanted);
        var kind = match.Success ? Kinds.FirstOrDefault(k => k.Code == match.Groups[1].Value) : null;
        if (kind is null)
            return (null, null, Fail("invalid", $"Reference not recognised: “{Clip(reference)}”. Expected form: INC-2026-0012, CHG-2026-0003, CI-2026-0042…"));
        if (only is not null && !only.Contains(kind.Type))
            return (null, null, Fail("invalid", $"{wanted} is {kind.Label}: this tool expects "
                + string.Join(" or ", Kinds.Where(k => only.Contains(k.Type)).Select(k => k.Label)) + "."));
        var list = await api.GetAsync($"api/{kind.Path}?q={Uri.EscapeDataString(wanted)}", ct);
        if (!list.Ok) return (null, null, FromStatus(list, wanted));
        var item = (list.Body as JsonArray ?? []).OfType<JsonObject>()
            .FirstOrDefault(o => string.Equals(Text(o["reference"]), wanted, StringComparison.OrdinalIgnoreCase));
        return item is null ? (null, null, Fail("not found", $"Not found: {wanted}.")) : (kind, item, null);
    }

    /// <summary>MCP-09 : exécute un outil, puis écrit au journal compte, jeton, outil, résultats, durée et issue ; jamais le contenu.</summary>
    private async Task<CallToolResult> RunAsync(string tool, Func<Shaper, Task<Answer>> body, CancellationToken ct)
    {
        var watch = Stopwatch.StartNew();
        Answer answer;
        try { answer = await body(new Shaper(Limits)); }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("MCP tool {Tool}: API unreachable or unreadable response ({Error})", tool, ex.GetType().Name);
            answer = Fail("unavailable", "S-Aloha does not respond: try again in a few minutes.");
        }
        var caller = McpHost.CallerOf(context.HttpContext);
        logger.LogInformation("MCP tool {Tool} for {Username}, token {TokenId}: {Outcome}, {Results} result(s), {DurationMs} ms",
            tool, caller?.Username, caller?.TokenId, answer.Outcome, answer.Count, watch.ElapsedMilliseconds);
        return answer.Result;
    }

    private static Answer Done(JsonObject payload, Shaper shaper, int count)
    {
        payload["truncated"] = shaper.Truncated;
        return new Answer("ok", count, new CallToolResult { Content = [new TextContentBlock { Text = payload.ToJsonString() }] });
    }

    private static Answer Fail(string outcome, string message) =>
        new(outcome, 0, new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = message }] });

    /// <summary>MCP-06 : hors de portée (404, 403) se dit « introuvable », jamais « interdit ».</summary>
    private static Answer FromStatus(ApiAnswer answer, string what) => answer.Status switch
    {
        HttpStatusCode.NotFound or HttpStatusCode.Forbidden => Fail("not found", $"Not found: {what}."),
        HttpStatusCode.Unauthorized => Fail("refuse",
            "Token refused by S-Aloha (expired, revoked, or account removed): create one in Preferences › Access tokens."),
        HttpStatusCode.ServiceUnavailable => Fail("unavailable", "S-Aloha is temporarily unavailable: try again in a few minutes."),
        _ => Fail("error", $"S-Aloha answered {(int)answer.Status} for {what}."),
    };

    private int Clamp(int limit, int fallback) => limit <= 0 ? Math.Min(fallback, Limits.MaxResults) : Math.Min(limit, Limits.MaxResults);

    private static int IdOf(JsonObject item) => item["id"]!.GetValue<int>();

    private static string Reference(JsonObject item) => Text(item["reference"]) ?? "";

    private static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static string Clip(string? text) => text is null ? "" : text.Length > 40 ? text[..40] + "…" : text;
}
