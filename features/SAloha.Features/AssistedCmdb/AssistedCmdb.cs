using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.AssistedCmdb;

/// <summary>
/// Assisted CMDB (key <c>assisted-cmdb</c>, docs/reference/assisted-cmdb.md). An analysis run by a manager
/// arrives through the feed (<c>analysis.requested</c>, CMA-01); the container reads its CIs (the selection, or the perimeter page
/// after page), submits them to the language model in batches, one request per task and per batch, and delivers the proposals
/// kept (OPT-14), which a manager decides (CMA-03). It reports after each batch; a failing model puts
/// the analysis in failure, with the reason given (OPT-28). Rename, Normalise, Reclassify and Criticality go by batches of CIs (CMA-02);
/// Link submits only the CIs whose description cites another CI of the analysis; Merge, the candidate pairs of the whole
/// analysis, preselected here, by requests of 50 at most (CMA-06). The Admin's settings (CMA-12) are read again for
/// each analysis.
/// </summary>
public class AssistedCmdb(ApiClient api, LanguageModelClient model, ILogger<AssistedCmdb> log) : IContainerFeature, IEventHandler
{
    public const string FeatureKey = "assisted-cmdb";
    /// <summary>CIs per request to the model: enough to compare, few enough for a short answer and a bounded delay.</summary>
    public const int BatchSize = 20;
    public static readonly string[] Supported =
        [CmdbTasks.Rename, CmdbTasks.Normalize, CmdbTasks.Reclassify, CmdbTasks.Criticality, Relations.Task, Duplicates.Task];

    public string Key => FeatureKey;
    public string Feature => FeatureKey;
    public IReadOnlyCollection<string> Types { get; } = ["analysis.requested", "discovery.finished"];

    public async Task HandleAsync(FeatureEvent e, CancellationToken ct)
    {
        if (e.EntityType == "discovery-job")
        {
            await StagingAsync(e.EntityId, ct);
            return;
        }
        if (e.EntityType != "cmdb-analysis") return;
        var analysis = await api.AnalysisAsync(e.EntityId, ct);
        // Replayed after a restart, or already taken: an analysis that is no longer queued is not redone.
        if (analysis is null || analysis.Status != "Queued") return;
        if (!await api.ReportAnalysisAsync(analysis.Id, new AnalysisReport("In progress"), ct)) return;

        int proposals = 0, rejected = 0;
        // One request to the model: the validated output, or null (non-compliant twice: counted, we go on); a failing
        // or too slow model stops the analysis (OPT-28).
        async Task<System.Text.Json.JsonElement?> AskAsync(string task, string instructions, string input, System.Text.Json.JsonElement schema,
            Pseudonymizer pseudo)
        {
            var result = await model.RunAsync(new LanguageModelTask(FeatureKey, task, CmdbTasks.PromptVersion, instructions, input, schema), pseudo, ct);
            rejected += result.Call.Rejected;
            if (result.Call.Outcome is LanguageModelClient.Error or LanguageModelClient.Timeout)
                throw new ModelFailed(result.Call.Error ?? "Language model failed.");
            return result.Output;
        }
        async Task ProposeAsync(int ci, string field, string value, string reasons)
        {
            if (await api.ProposeAsync(new ProposalInput(FeatureKey, "ci", ci, field, value, reasons, [], null), ct)) proposals++;
            else rejected++;
        }
        Task KeepAliveAsync() => api.ReportAnalysisAsync(analysis.Id, new AnalysisReport("In progress", null, proposals, rejected), ct);

        try
        {
            // CMA-12: a task the Admin has withdrawn since the run is not handled; the pairs go by requests of
            // the set size, 50 at most (CMA-06). Without readable settings, the default ones.
            var settings = await api.CmdbSettingsAsync(ct);
            var tasks = analysis.Tasks.Where(t => Supported.Contains(t) && (settings?.Tasks is not { } offered || offered.Contains(t))).ToList();
            var pairsPerRequest = Math.Clamp(settings?.PairsPerRequest ?? Duplicates.PairsPerRequest, 1, Duplicates.PairsPerRequest);
            var naming = tasks.Contains(CmdbTasks.Rename) ? await api.NamingAsync(ct) : [];
            var named = naming.Select(n => n.CiType).ToHashSet();
            var items = await ItemsAsync(analysis, ct);
            var titles = items.ToDictionary(c => c.Id, c => c.Title ?? "");
            var perBatch = tasks.Where(t => t != Duplicates.Task && t != Relations.Task).ToList();
            foreach (var batch in perBatch.Count == 0 ? [] : items.Chunk(BatchSize))
            {
                foreach (var task in perBatch)
                {
                    // CMA-04: without a convention for a type, Rename does not apply to it; Criticality targets only the applications without a criticality.
                    var subject = task switch
                    {
                        CmdbTasks.Rename => batch.Where(c => named.Contains(c.CiType ?? "")).ToList(),
                        CmdbTasks.Criticality => batch.Where(CmdbTasks.NeedsCriticality).ToList(),
                        _ => batch.ToList(),
                    };
                    if (subject.Count == 0) continue;
                    var pseudo = new Pseudonymizer();
                    var output = await AskAsync(task, CmdbTasks.Instructions(task, naming.Where(n => subject.Any(c => c.CiType == n.CiType)).ToList()),
                        CmdbTasks.Input(subject, titles, pseudo), CmdbTasks.SchemaOf(task), pseudo);
                    if (output is not { } valid) continue;
                    var (kept, refused) = CmdbTasks.Read(task, valid, subject.ToDictionary(c => c.Id), named);
                    rejected += refused;
                    foreach (var p in kept) await ProposeAsync(p.Ci, p.Field, p.Value, p.Reasons);
                }
                // The report of each batch keeps the analysis alive on the API side.
                await KeepAliveAsync();
            }
            if (tasks.Contains(Relations.Task))
            {
                // CMA-02: only the CIs whose description cites another CI of the analysis, with those targets alone.
                var analysed = items.Select(c => c.Id).ToHashSet();
                foreach (var chunk in Relations.Subjects(items).Chunk(Relations.SourcesPerRequest))
                {
                    var pseudo = new Pseudonymizer();
                    if (await AskAsync(Relations.Task, Relations.Instructions, Relations.Input(chunk, titles, pseudo), Relations.Schema, pseudo) is { } output)
                    {
                        var (kept, refused) = Relations.Read(output, chunk, analysed);
                        rejected += refused;
                        foreach (var r in kept) await ProposeAsync(r.Source, "relation", $"{r.Target}|{r.Type}", r.Reasons);
                    }
                    await KeepAliveAsync();
                }
            }
            if (tasks.Contains(Duplicates.Task))
            {
                // CMA-06: the model judges only the preselected pairs, never a rejected pair.
                var declined = await api.DeclinedPairsAsync(analysis.PerimeterId, ct);
                var byId = items.ToDictionary(c => c.Id);
                foreach (var chunk in Duplicates.Candidates(items, declined).Chunk(pairsPerRequest))
                {
                    var pseudo = new Pseudonymizer();
                    if (await AskAsync(Duplicates.Task, Duplicates.Instructions, Duplicates.Input(chunk, byId, titles, pseudo), Duplicates.Schema, pseudo) is { } output)
                    {
                        var (kept, refused) = Duplicates.Read(output, chunk);
                        rejected += refused;
                        foreach (var m in kept) await ProposeAsync(m.Duplicate, "merge", m.Keep.ToString(), m.Reasons);
                    }
                    await KeepAliveAsync();
                }
            }
            await api.ReportAnalysisAsync(analysis.Id, new AnalysisReport("Done", null, proposals, rejected), ct);
        }
        catch (ModelFailed failure)
        {
            await api.ReportAnalysisAsync(analysis.Id, new AnalysisReport("Failed", failure.Message, proposals, rejected), ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException && !ct.IsCancellationRequested)
        {
            log.LogWarning("Analysis {Id} failed: {Error}", analysis.Id, ex.Message.Split('\n')[0]);
            await api.ReportAnalysisAsync(analysis.Id, new AnalysisReport("Failed", $"Could not read or submit: {ex.Message.Split('\n')[0]}",
                proposals, rejected), ct);
        }
    }

    /// <summary>The model failing or too slow: the analysis stops, in failure, with this reason (OPT-28).</summary>
    private sealed class ModelFailed(string reason) : Exception(reason);

    /// <summary>
    /// CMA-08: at the end of a discovery task whose option is ticked, a candidate CI or a type for each asset it
    /// leaves in the staging area, by requests of 20 assets. Nothing is redone: the task's next run refreshes the proposals.
    /// A failing model stops the assistance, logged, with no other effect.
    /// </summary>
    private async Task StagingAsync(int jobId, CancellationToken ct)
    {
        var read = await api.StagingAsync(jobId, ct);
        if (read is null || !read.Job.AssistedCmdb || read.Assets.Count == 0) return;
        var items = new List<CiRecord>();
        for (var after = 0; ;)
        {
            var page = await api.PerimeterItemsAsync(read.Job.PerimeterId, after, ct);
            items.AddRange(page.Where(c => c.PerimeterId == read.Job.PerimeterId));
            if (page.Count == 0) break;
            after = page[^1].Id;
        }
        foreach (var chunk in Staging.Subjects(read.Assets.Where(a => a.PerimeterId == read.Job.PerimeterId).ToList(), items).Chunk(Staging.AssetsPerRequest))
        {
            var pseudo = new Pseudonymizer();
            var result = await model.RunAsync(new LanguageModelTask(FeatureKey, Staging.Task, CmdbTasks.PromptVersion, Staging.Instructions,
                Staging.Input(chunk, pseudo), Staging.Schema), pseudo, ct);
            if (result.Call.Outcome is LanguageModelClient.Error or LanguageModelClient.Timeout)
            {
                log.LogWarning("Staging area help for job {Job} stopped: {Error}", jobId, result.Call.Error);
                return;
            }
            if (result.Output is not { } output) continue;
            foreach (var p in Staging.Read(output, chunk).Kept)
                await api.ProposeAsync(new ProposalInput(FeatureKey, "asset", p.Asset, p.Field, p.Value, p.Reasons, [], null), ct);
        }
    }

    /// <summary>The CIs of the analysis: the selection (by 50), or the perimeter page after page.</summary>
    private async Task<List<CiRecord>> ItemsAsync(AnalysisData analysis, CancellationToken ct)
    {
        var items = new List<CiRecord>();
        if (analysis.ConfigurationItemIds is { } ids)
        {
            foreach (var chunk in ids.Chunk(50)) items.AddRange(await api.CiRecordsAsync(chunk, ct));
            // A selection never leaves the perimeter of the analysis (CMA-07).
            return items.Where(c => c.PerimeterId == analysis.PerimeterId && c.Status != "Retired").ToList();
        }
        for (var after = 0; ;)
        {
            var page = await api.PerimeterItemsAsync(analysis.PerimeterId, after, ct);
            items.AddRange(page.Where(c => c.PerimeterId == analysis.PerimeterId));
            if (page.Count == 0) return items;
            after = page[^1].Id;
        }
    }
}
