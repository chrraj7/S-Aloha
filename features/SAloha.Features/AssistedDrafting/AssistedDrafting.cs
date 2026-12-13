using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedDrafting;

/// <summary>
/// Assisted drafting (key <c>assisted-drafting</c>, docs/reference/assisted-drafting.md, ADR-0030). A request made by
/// a user arrives through the feed (<c>drafting.requested</c>, RED-02); the container takes it (In progress), reads its sources
/// with the requester's rights (RED-03, RED-05), calls the model with priority over background analyses (RED-04), checks
/// the output — schema and form (RED-06), facts (RED-07) — then delivers the whole draft with its request (OPT-14), which
/// completes it, and reports. A failing model, two discarded answers, an unreadable source: the request goes to
/// Failed, with its reason. Nothing is produced automatically or recomputed (RED-09).
/// </summary>
public class AssistedDrafting(ApiClient api, LanguageModelClient model, ILogger<AssistedDrafting> log) : IContainerFeature, IEventHandler
{
    public const string FeatureKey = "assisted-drafting";

    public string Key => FeatureKey;
    public string Feature => FeatureKey;
    public IReadOnlyCollection<string> Types { get; } = ["drafting.requested"];

    /// <summary>A request that cannot succeed: its reason, returned to the API.</summary>
    private sealed class Refused(string reason) : Exception(reason);

    public async Task HandleAsync(FeatureEvent e, CancellationToken ct)
    {
        if (e.EntityType != "drafting-request") return;
        var request = await api.DraftingRequestAsync(e.EntityId, ct);
        // Replayed after a restart, or already taken: a request that is no longer Requested is not redone.
        if (request is null || request.Status != "Requested") return;
        if (!await api.ReportDraftingAsync(request.Id, new DraftingReport("In progress"), ct)) return;
        int schema = 0, facts = 0;
        try
        {
            // RED-13: a task the Admin has withdrawn since the request is not handled.
            if ((await api.DraftingSettingsAsync(ct))?.Tasks is { } offered && !offered.Contains(request.Task))
                throw new Refused("Task removed by the administrator since the request.");
            var limits = request.Limits ?? new DraftingLimits();
            var pseudo = new Pseudonymizer();
            var sources = request.Task switch
            {
                DraftingTasks.Article => await ArticleSourcesAsync(request, limits, pseudo, ct),
                DraftingTasks.Review => await ReviewSourcesAsync(request, limits, pseudo, ct),
                _ => throw new Refused($"Unknown task: “{request.Task}”."),
            };
            await DeclareAccountsAsync(request, sources, pseudo, ct);
            // RED-08: a published article is read by the whole organisation; its accounts and emails are never restored.
            if (request.Task == DraftingTasks.Article) pseudo.Hold(Pseudonymizer.Account, Pseudonymizer.Mail);

            var result = await model.RunAsync(DraftingTasks.Task(request.Task, sources), pseudo, ct);
            (schema, facts) = (result.Call.Rejected - result.RejectedFacts, result.RejectedFacts);
            if (result.Call.Outcome is LanguageModelClient.Error or LanguageModelClient.Timeout)
                throw new Refused(result.Call.Error ?? "Language model failed.");
            if (result.Output is not { } output)
                throw new Refused($"Draft discarded twice: {result.Call.Error}");

            var draft = DraftingTasks.Read(request.Task, output, pseudo, sources, request.PerimeterName);
            var field = request.Task == DraftingTasks.Article ? "article" : "description";
            if (!await api.ProposeAsync(new ProposalInput(FeatureKey, request.TargetType, request.TargetId, field, draft.Value, draft.Reasons,
                    draft.Cited, null, request.Id), ct))
                throw new Refused("Draft refused by the API (request finished, record gone or value out of bounds).");
            // Delivery has completed the request; this report now only adds the discarded drafts (RED-11).
            await api.ReportDraftingAsync(request.Id, new DraftingReport("Done", null, schema, facts), ct);
        }
        catch (Refused refused)
        {
            await api.ReportDraftingAsync(request.Id, new DraftingReport("Failed", Cut(refused.Message), schema, facts), ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException && !ct.IsCancellationRequested)
        {
            log.LogWarning("Draft request {Id} failed: {Error}", request.Id, ex.Message.Split('\n')[0]);
            await api.ReportDraftingAsync(request.Id, new DraftingReport("Failed", Cut($"Could not read or submit: {ex.Message.Split('\n')[0]}"),
                schema, facts), ct);
        }
    }

    private static string Cut(string reason) => reason.Length <= 500 ? reason : reason[..497] + "…";

    /// <summary>Names submitted to the directory per request, at most (the API's bound).</summary>
    public const int MaxAccountNames = 50;

    /// <summary>
    /// RED-08, OPT-24: a <c>firstname.lastname</c> name in the sources that the directory knows is an account, not a host name: declared
    /// as such, it goes under an ACCOUNT token and is never restored in an article. Directory unreachable: an article does not
    /// go (the request goes to Failed, to be redone); a review, of which nothing is kept, goes with the reasons only.
    /// </summary>
    private async Task DeclareAccountsAsync(DraftingRequestData request, DraftSources sources, Pseudonymizer pseudo, CancellationToken ct)
    {
        var names = Pseudonymizer.AccountCandidates(sources.Text, MaxAccountNames);
        if (names.Count == 0) return;
        var accounts = await api.DraftAccountsAsync(request.Id, names, ct);
        if (accounts is null && request.Task == DraftingTasks.Article)
            throw new Refused("Directory unreachable: the accounts quoted by the incident cannot be checked before sending to the model (RED-08). Ask again later.");
        foreach (var account in accounts ?? []) pseudo.Declare(Pseudonymizer.Account, account);
    }

    /// <summary>RED-01, RED-05: the resolved incident and its comments, as the requester sees them.</summary>
    private async Task<DraftSources> ArticleSourcesAsync(DraftingRequestData r, DraftingLimits limits, Pseudonymizer pseudo, CancellationToken ct)
    {
        var read = await api.DraftRecordAsync(r.Id, "incident", r.TargetId, ct);
        if (read?.Incident is not { } incident) throw new Refused("Incident not found, or outside the requester's perimeters.");
        if (string.IsNullOrWhiteSpace(incident.Resolution)) throw new Refused("The incident's resolution is not filled in.");
        var comments = await api.DraftCommentsAsync(r.Id, "incident", incident.Id, ct);
        return DraftingSources.Article(incident, comments, limits, pseudo);
    }

    /// <summary>
    /// RED-01, RED-05: the problem and each of its major incidents that the requester sees — audit log, visible children
    /// and their attachment, comments. An incident or a child they cannot see does not enter the sources (RED-03).
    /// </summary>
    private async Task<DraftSources> ReviewSourcesAsync(DraftingRequestData r, DraftingLimits limits, Pseudonymizer pseudo, CancellationToken ct)
    {
        var read = await api.DraftRecordAsync(r.Id, "problem", r.TargetId, ct);
        if (read?.Problem is not { } problem) throw new Refused("Problem not found, or outside the requester's perimeters.");
        var majors = new List<DraftingSources.Major>();
        foreach (var link in (read.Links ?? []).Where(l => l.Type == "incident").OrderBy(l => l.Id))
        {
            if (majors.Count == DraftingSources.MaxMajors) break;
            var source = await api.DraftRecordAsync(r.Id, "incident", link.Id, ct);
            if (source?.Incident is not { IsMajor: true } incident) continue;
            var children = new List<DraftIncident>();
            var attached = new Dictionary<int, DateTime>();
            foreach (var childId in (source.ChildIds ?? []).Take(DraftingSources.MaxChildrenRead))
            {
                if ((await api.DraftRecordAsync(r.Id, "incident", childId, ct))?.Incident is not { } child) continue;
                children.Add(child);
                // The attachment: the last line of its log that links it to this major incident (INC-16, field
                // "parent incident", references of the old and the new parent).
                if ((await api.DraftHistoryAsync(r.Id, "incident", childId, ct)).LastOrDefault(h => h.Field == DraftingSources.ParentField
                        && h.NewValue == incident.Reference) is { } line)
                    attached[childId] = line.At;
            }
            majors.Add(new DraftingSources.Major(incident, await api.DraftHistoryAsync(r.Id, "incident", incident.Id, ct), children, attached,
                await api.DraftCommentsAsync(r.Id, "incident", incident.Id, ct)));
        }
        if (majors.Count == 0) throw new Refused("No major incident linked to the problem is visible to the requester.");
        return DraftingSources.Review(problem, majors, limits, DraftingSources.Zone(r.TimeZone), pseudo);
    }
}
