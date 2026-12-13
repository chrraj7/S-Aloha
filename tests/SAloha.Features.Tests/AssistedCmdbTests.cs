using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using SAloha.Features.AssistedCmdb;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.Tests;

/// <summary>CMA-07, CMA-09: the input of a batch and the reading of the proposals, as pure functions.</summary>
public class CmdbTasksTests
{
    private static CiRecord Ci(int id, string title, string type = "Server", string? os = null, string? description = null, string? ip = null,
        string? serial = null, int perimeter = 7) =>
        new(id, perimeter, $"CI-{id}", title, description, "In service", type, "Production", os, null, null, serial, ip, null, "hery.rakoto",
            [new CiRelationRead(id, 3, "Hosts")], []);

    [Fact]
    public void CMA_07_only_the_useful_fields_go_and_the_sensitive_values_are_masked()
    {
        var pseudo = new Pseudonymizer();
        var ci = Ci(1, "srvpaie1", os: "Win2019 std", description: "Paie, joignable en 10.1.2.3, série SN-7781-AX. " + new string('x', 1200),
            ip: "10.1.2.3", serial: "SN-7781-AX");
        var input = pseudo.Apply(CmdbTasks.Input([ci], new Dictionary<int, string> { [1] = "srvpaie1", [3] = "base-paie" }, pseudo));
        foreach (var secret in new[] { "10.1.2.3", "SN-7781-AX", "hery.rakoto" }) Assert.DoesNotContain(secret, input);
        var item = JsonDocument.Parse(input).RootElement[0];
        Assert.Equal(["id", "name", "type", "environment", "operatingSystem", "vendor", "model", "description", "relations"],
            item.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Hosts base-paie", item.GetProperty("relations")[0].GetString());
        Assert.True(item.GetProperty("description").GetString()!.Length <= 1000);
    }

    [Fact]
    public void CMA_09_a_proposal_outside_the_batch_empty_or_without_a_convention_is_discarded_and_counted()
    {
        var batch = new[] { Ci(1, "srvpaie1", os: "Win2019 std"), Ci(2, "base-paie", type: "Database") }.ToDictionary(c => c.Id);
        var normalize = JsonDocument.Parse("""
            { "proposals": [
              { "ci": 1, "field": "operatingSystem", "value": "Windows Server 2019 Standard", "reason": "Écriture normalisée." },
              { "ci": 1, "field": "operatingSystem", "value": "Windows 2019", "reason": "Second avis : ignoré." },
              { "ci": 2, "field": "vendor", "value": "  ", "reason": "Vide : écarté." },
              { "ci": 99, "field": "model", "value": "DL380", "reason": "Hors du lot : écarté." },
              { "ci": 2, "field": "operatingSystem", "value": "SQL Server 2019", "reason": "Champ vide : rien à normaliser, écarté." } ] }
            """).RootElement;
        var (kept, rejected) = CmdbTasks.Read(CmdbTasks.Normalize, normalize, batch, new HashSet<string>());
        Assert.Equal([new CmdbProposal(1, "operatingSystem", "Windows Server 2019 Standard", "Écriture normalisée.")], kept);
        Assert.Equal(3, rejected);

        // Renaming a type without a convention: discarded; keeping the same name: ignored.
        var rename = JsonDocument.Parse("""
            { "proposals": [ { "ci": 1, "name": "SRV-PAIE-01", "reason": "Convention des serveurs." },
              { "ci": 2, "name": "BDD-PAIE-01", "reason": "Pas de convention : écarté." }, { "ci": 1, "name": "srvpaie1", "reason": "Inchangé." } ] }
            """).RootElement;
        (kept, rejected) = CmdbTasks.Read(CmdbTasks.Rename, rename, batch, new HashSet<string> { "Server" });
        Assert.Equal([("title", "SRV-PAIE-01")], kept.Select(k => (k.Field, k.Value)));
        Assert.Equal(1, rejected);
        // The schema bounds the types and the fields (OPT-25): a type outside the list never reaches the reading.
        Assert.NotNull(SchemaCheck.Error(JsonDocument.Parse("""{ "proposals": [ { "ci": 1, "type": "Imprimante", "reason": "-" } ] }""").RootElement,
            CmdbTasks.ReclassifySchema));
    }
}

/// <summary>CMA-06, CMA-09: preselection of the candidate duplicates and reading of the merges, as pure functions.</summary>
public class DuplicatesTests
{
    private static CiRecord Ci(int id, string title, string type = "Server", string environment = "Production") =>
        new(id, 7, $"CI-{id}", title, null, "In service", type, environment, null, null, null, null, null, null, null, [], []);

    [Fact]
    public void CMA_06_names_close_once_normalised_but_not_two_different_numbers()
    {
        Assert.True(Duplicates.Closeness("srvpaie1", "SRV-PAIE-01") >= Duplicates.MinSimilarity);   // case, hyphens, leading zero
        Assert.Equal(0.6, Duplicates.Closeness("Serveur paie prod", "SRV-PAIE-01"));                // shared distinctive word
        Assert.Equal(0, Duplicates.Closeness("SRV-PAIE-01", "SRV-PAIE-02"));                        // two numbered servers
        Assert.Equal(0, Duplicates.Closeness("SRV-MAIL-01", "SRV-PAIE-01"));                        // only the pattern looks alike
        Assert.Equal(0, Duplicates.Closeness("Server prod", "Server staging"));                      // common words only
        Assert.Equal("serveur paie prod", Duplicates.Normalize("  Serveur PAIE — prod !"));
    }

    [Fact]
    public void CMA_06_pairs_of_the_same_environment_with_compatible_types_without_the_rejected_pairs()
    {
        var items = new[]
        {
            Ci(1, "srvpaie1"), Ci(2, "SRV-PAIE-01"), Ci(3, "Serveur paie prod", "Other"), Ci(4, "SRV-PAIE-01", environment: "Acceptance"),
            Ci(5, "SRV-PAIE-01", "Database"), Ci(6, "Gestion RH", "Application"), Ci(7, "gestion-rh", "Software"),
        };
        var pairs = Duplicates.Candidates(items, new HashSet<(int, int)> { (2, 3) });
        // 6-7 (same name, Application and Software), 1-2 (close), 1-3 and 3-5 ("paie", Other compatible with any type); 2-3 rejected;
        // 4 in Acceptance, 5 of a type incompatible with the servers.
        Assert.Equal([(6, 7), (1, 2), (1, 3), (3, 5)], pairs.Select(p => (p.A, p.B)));
        Assert.True(pairs[0].Score > pairs[^1].Score);
    }

    [Fact]
    public void CMA_07_CMA_09_the_pairs_go_pseudonymised_and_a_merge_outside_the_submitted_pairs_is_discarded()
    {
        var a = Ci(1, "srvpaie1") with { IpAddress = "10.1.2.3", SerialNumber = "SN-7781-AX", Description = "Paie, en 10.1.2.3, série SN-7781-AX." };
        var b = Ci(2, "SRV-PAIE-01");
        var pseudo = new Pseudonymizer();
        var input = pseudo.Apply(Duplicates.Input([new CandidatePair(1, 2, 0.9)], new[] { a, b }.ToDictionary(c => c.Id),
            new Dictionary<int, string> { [1] = "srvpaie1", [2] = "SRV-PAIE-01" }, pseudo));
        foreach (var secret in new[] { "10.1.2.3", "SN-7781-AX" }) Assert.DoesNotContain(secret, input);
        var pair = JsonDocument.Parse(input).RootElement[0];
        Assert.Equal((1, 2), (pair.GetProperty("a").GetProperty("id").GetInt32(), pair.GetProperty("b").GetProperty("id").GetInt32()));

        var output = JsonDocument.Parse("""
            { "proposals": [
              { "keep": 2, "duplicate": 1, "reason": "Même serveur, nom selon la convention." },
              { "keep": 1, "duplicate": 2, "reason": "Second avis sur la même paire : ignoré." },
              { "keep": 2, "duplicate": 3, "reason": "Paire non soumise : écartée." },
              { "keep": 1, "duplicate": 1, "reason": "Avec lui-même : écartée." } ] }
            """).RootElement;
        var (kept, rejected) = Duplicates.Read(output, [new CandidatePair(1, 2, 0.9)]);
        Assert.Equal([new MergeProposal(1, 2, "Même serveur, nom selon la convention.")], kept);
        Assert.Equal(2, rejected);
        Assert.Null(SchemaCheck.Error(output, Duplicates.Schema));
    }
}

/// <summary>CMA-02, CMA-09: Link (CIs cited by the descriptions) and Criticality (applications without a criticality), as pure functions.</summary>
public class RelationsTests
{
    private static CiRecord Ci(int id, string title, string type = "Server", string? description = null, string? criticality = null,
        List<CiRelationRead>? outgoing = null) =>
        new(id, 7, $"CI-2026-00{id}", title, description, "In service", type, "Production", null, null, null, null, null, null, null, outgoing ?? [], [],
            criticality);

    [Fact]
    public void CMA_02_only_the_CIs_whose_description_cites_another_CI_of_the_analysis_are_submitted_with_those_targets()
    {
        var items = new[]
        {
            Ci(11, "APP-PAIE", "Application", "Lit ses données dans BDD-PAIE ; tourne sur la VM CI-2026-0013."),
            Ci(12, "BDD-PAIE", "Database"),
            Ci(13, "VM-01"),
            Ci(14, "SRV-WEB", description: "Serveur web public, sans dépendance."),
            Ci(15, "RH", "Application", "Interface avec la paie RH."),   // "RH": name too short to be recognised
        };
        var subjects = Relations.Subjects(items);
        var subject = Assert.Single(subjects);
        Assert.Equal(11, subject.Source.Id);
        Assert.Equal([12, 13], subject.Targets.Select(t => t.Id));
    }

    [Fact]
    public void CMA_09_a_relationship_outside_the_analysis_to_itself_or_existing_is_discarded_and_a_criticality_targets_only_an_application_without_criticality()
    {
        var app = Ci(11, "APP-PAIE", "Application", "Lit BDD-PAIE.", outgoing: [new CiRelationRead(11, 13, "Depends on")]);
        var subjects = new[] { new RelationSubject(app, [Ci(12, "BDD-PAIE", "Database")]) };
        var output = JsonDocument.Parse("""
            { "proposals": [
              { "source": 11, "target": 12, "relation": "Depends on", "reason": "La description cite la base." },
              { "source": 11, "target": 12, "relation": "Depends on", "reason": "Deux fois : ignorée." },
              { "source": 11, "target": 11, "relation": "Depends on", "reason": "Vers soi : écartée." },
              { "source": 11, "target": 13, "relation": "Depends on", "reason": "Existe déjà : écartée." },
              { "source": 11, "target": 99, "relation": "Hosts", "reason": "Hors de l'analyse : écartée." },
              { "source": 12, "target": 11, "relation": "Hosts", "reason": "Source non soumise : écartée." } ] }
            """).RootElement;
        var (kept, rejected) = Relations.Read(output, subjects, new HashSet<int> { 11, 12, 13 });
        Assert.Equal([new RelationProposal(11, 12, "Depends on", "La description cite la base.")], kept);
        Assert.Equal(4, rejected);
        Assert.NotNull(SchemaCheck.Error(JsonDocument.Parse("""{ "proposals": [ { "source": 11, "target": 12, "relation": "Utilise", "reason": "-" } ] }""").RootElement,
            Relations.Schema));

        var batch = new[] { Ci(21, "Paie", "Application"), Ci(22, "Messagerie", "Application", criticality: "Major"), Ci(23, "srv1") }.ToDictionary(c => c.Id);
        var criticality = JsonDocument.Parse("""
            { "proposals": [ { "ci": 21, "criticality": "Vital", "reason": "La paie arrête l'activité." },
              { "ci": 22, "criticality": "Vital", "reason": "A déjà sa criticité : écartée." },
              { "ci": 23, "criticality": "Minor", "reason": "Pas une application : écartée." } ] }
            """).RootElement;
        var (critical, refused) = CmdbTasks.Read(CmdbTasks.Criticality, criticality, batch, new HashSet<string>());
        Assert.Equal([new CmdbProposal(21, "criticality", "Vital", "La paie arrête l'activité.")], critical);
        Assert.Equal(2, refused);
    }
}

/// <summary>CMA-08: staging area assistance, preselected candidates and reading of the answers, as pure functions.</summary>
public class StagingTests
{
    private static CiRecord Ci(int id, string title, string type = "Server", string status = "In service", int perimeter = 7) =>
        new(id, perimeter, $"CI-{id}", title, null, status, type, "Production", null, null, null, null, null, null, null, [], []);

    private static StagingAsset Asset(int id, string host, int? matched = null, string type = "Server") =>
        new(id, 7, "To reconcile", host, "10.9.0.4", "00:11:22:33:44:55", "SN-77-AX", null, null, "Linux", type, "22,443", "IpSweep", false, matched);

    [Fact]
    public void CMA_08_candidate_servers_or_equipment_of_the_perimeter_with_close_names_and_the_CI_in_conflict()
    {
        var items = new[]
        {
            Ci(1, "SRV-PAIE-01"), Ci(2, "srvpaie1", "Application"), Ci(3, "SRV-PAIE-01-old", status: "Retired"), Ci(4, "srvpaie1", perimeter: 8),
            Ci(5, "SRV-MAIL-01"), Ci(6, "NAS-01", "Storage"),
        };
        var subjects = Staging.Subjects([Asset(10, "srvpaie1.siege.local"), Asset(11, "inconnu-77", matched: 6)], items);
        Assert.Equal([1], subjects[0].Candidates.Select(c => c.Id));   // neither the application, nor the retired one, nor the other perimeter
        Assert.Equal([6], subjects[1].Candidates.Select(c => c.Id));   // the CI that CFG-41 found in conflict
    }

    [Fact]
    public void CMA_07_CMA_09_asset_pseudonymised_and_answer_outside_the_candidates_discarded()
    {
        var subjects = Staging.Subjects([Asset(10, "srvpaie1.siege.local"), Asset(11, "imprimante-3")], [Ci(1, "srvpaie1")]);
        var pseudo = new Pseudonymizer();
        var input = pseudo.Apply(Staging.Input(subjects, pseudo));
        foreach (var secret in new[] { "srvpaie1", "10.9.0.4", "00:11:22:33:44:55", "SN-77-AX" }) Assert.DoesNotContain(secret, input);
        // The CI that carries the host name receives the same token as the asset.
        var first = JsonDocument.Parse(input).RootElement[0];
        Assert.Equal(first.GetProperty("candidates")[0].GetProperty("name").GetString(), first.GetProperty("name").GetString());
        Assert.StartsWith("HOST", first.GetProperty("name").GetString());

        var output = JsonDocument.Parse("""
            { "proposals": [
              { "asset": 10, "ci": 1, "type": "Server", "reason": "Même nom d'hôte." },
              { "asset": 10, "ci": 0, "type": "Network", "reason": "Second avis : ignoré." },
              { "asset": 11, "ci": 0, "type": "Workstation", "reason": "Ports d'impression." },
              { "asset": 11, "ci": 1, "type": "Server", "reason": "Pas son candidat : écarté." },
              { "asset": 99, "ci": 0, "type": "Other", "reason": "Hors de la requête : écarté." } ] }
            """).RootElement;
        var (kept, rejected) = Staging.Read(output, subjects);
        Assert.Equal([new StagingProposal(10, "matchedCiId", "1", "Même nom d'hôte."), new StagingProposal(11, "ciType", "Workstation", "Ports d'impression.")], kept);
        Assert.Equal(2, rejected);
        Assert.Null(SchemaCheck.Error(output, Staging.Schema));
    }
}

/// <summary>Fake internal port of the API and fake model: an analysis, its CIs, the conventions, the proposals and the reports.</summary>
public sealed class FakeCmdbApi : IAsyncLifetime
{
    private WebApplication app = null!;
    public string Url { get; private set; } = "";
    public readonly ConcurrentQueue<object> Events = new();
    public readonly ConcurrentDictionary<int, object> Analyses = new();
    public readonly ConcurrentQueue<(int Id, JsonElement Report)> Reports = new();
    public readonly ConcurrentQueue<JsonElement> Proposals = new();
    public readonly ConcurrentQueue<JsonElement> ModelRequests = new();
    public volatile object[] Items = [];
    public volatile object[] Naming = [];
    /// <summary>CMA-06: rejected pairs served to the container.</summary>
    public volatile int[][] Declined = [];
    /// <summary>CMA-08: the discovery task and its assets left in the staging area.</summary>
    public volatile object? StagingRead;
    /// <summary>CMA-12: Assisted CMDB settings; missing: 404, the container keeps the default ones.</summary>
    public volatile object? CmdbSettings;
    /// <summary>Model answer according to the task (name of the requested schema); missing: failure (500).</summary>
    public readonly ConcurrentDictionary<string, string> Replies = new();
    /// <summary>CMA-11: a real model (address ending in /v1, name, timeout) instead of the fake one; null: the fake one.</summary>
    public volatile string? ModelUrl;
    public volatile string ModelName = "qwen2.5:7b";
    public volatile int ModelTimeoutSeconds = 30;
    /// <summary>Traces of the calls to the model handed over by the container (OPT-27).</summary>
    public readonly ConcurrentQueue<JsonElement> Calls = new();

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        app = builder.Build();
        app.MapGet("/internal/events", (long after) =>
        {
            var list = Events.Select(e => JsonSerializer.SerializeToElement(e, JsonSerializerOptions.Web)).Where(e => e.GetProperty("id").GetInt64() > after).ToList();
            return Results.Json(new { events = list, next = list.Count > 0 ? list[^1].GetProperty("id").GetInt64() : after, gap = false });
        });
        app.MapGet("/internal/assisted-cmdb/analyses/{id:int}", (int id) => Analyses.TryGetValue(id, out var a) ? Results.Json(a) : Results.NotFound());
        app.MapPut("/internal/assisted-cmdb/analyses/{id:int}", async (int id, HttpContext c) =>
        {
            Reports.Enqueue((id, await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body)));
            return Results.Json(new { id });
        });
        app.MapGet("/internal/configuration-items", (int? perimeter, int? after, string? ids) =>
        {
            var all = Items.Select(i => JsonSerializer.SerializeToElement(i, JsonSerializerOptions.Web)).ToList();
            if (ids is not null)
            {
                var wanted = ids.Split(',').Select(int.Parse).ToHashSet();
                return Results.Json(all.Where(i => wanted.Contains(i.GetProperty("id").GetInt32())));
            }
            return Results.Json(all.Where(i => i.GetProperty("id").GetInt32() > (after ?? 0)));
        });
        app.MapGet("/internal/assisted-cmdb/naming", () => Results.Json(Naming));
        app.MapGet("/internal/assisted-cmdb/declined-pairs", (int perimeter) => Results.Json(Declined));
        app.MapGet("/internal/discovery/staging", (int job) => StagingRead is { } read ? Results.Json(read) : Results.NotFound());
        app.MapGet("/internal/features/assisted-cmdb/settings", () => CmdbSettings is { } settings ? Results.Json(settings) : Results.NotFound());
        app.MapPost("/internal/proposals", async (HttpContext c) =>
        {
            Proposals.Enqueue(await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body));
            return Results.Json(new { id = Proposals.Count, created = true }, statusCode: 201);
        });
        app.MapGet("/internal/language-model", () => Results.Json(new
        {
            enabled = true, location = "On-premises", url = ModelUrl ?? Url + "/v1", model = ModelName, key = (string?)null,
            timeoutSeconds = ModelTimeoutSeconds, maxResponseKb = 64,
        }));
        app.MapPost("/internal/language-model/calls", async (HttpContext c) =>
        {
            Calls.Enqueue(await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body));
            return Results.Json(new { id = Calls.Count }, statusCode: 201);
        });
        app.MapPost("/v1/chat/completions", async (HttpContext c) =>
        {
            var body = await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body);
            ModelRequests.Enqueue(body);
            var task = body.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString()!;
            return Replies.TryGetValue(task, out var content)
                ? Results.Json(new { choices = new[] { new { message = new { role = "assistant", content } } } })
                : Results.StatusCode(500);
        });
        await app.StartAsync();
        Url = app.Urls.Single();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();
}

/// <summary>Assisted CMDB end to end in the container: an analysis, Rename, Normalise, Reclassify (CMA-01, CMA-02, CMA-07, CMA-09).</summary>
public class AssistedCmdbTests(FakeCmdbApi api) : IClassFixture<FakeCmdbApi>
{
    private static long eventId;

    private WebApplicationFactory<Program> Container() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseSetting("Features:Token", FakeInternalApi.Token);
        b.UseSetting("Api:Url", api.Url);
        b.UseSetting("Events:PollMilliseconds", "50");
        b.UseSetting("Events:IdleMilliseconds", "100");
    });

    private static object Item(int id, string title, string type, string? os = null, string? description = null, string? ip = null, string? serial = null,
        int perimeter = 7) => new
        {
            id, perimeterId = perimeter, reference = $"CI-{id}", title, description, status = "In service", ciType = type, environment = "Production",
            operatingSystem = os, vendor = (string?)null, model = (string?)null, serialNumber = serial, ipAddress = ip, macAddress = (string?)null,
            ownerId = "hery.rakoto", outgoing = Array.Empty<object>(), incoming = Array.Empty<object>(),
        };

    private void Analysis(int id, string[] tasks, string status = "Queued", int perimeter = 7)
    {
        api.Analyses[id] = new { id, perimeterId = perimeter, tasks, configurationItemIds = (int[]?)null, status, itemCount = 3 };
        api.Events.Enqueue(new
        {
            id = Interlocked.Increment(ref eventId), type = "analysis.requested", entityType = "cmdb-analysis", entityId = id,
            perimeterId = perimeter, at = DateTime.UtcNow
        });
    }

    private async Task<JsonElement?> FinalReport(int id)
    {
        for (var i = 0; i < 200; i++)
        {
            var last = api.Reports.Where(r => r.Id == id).Select(r => r.Report).LastOrDefault();
            if (last.ValueKind == JsonValueKind.Object && last.GetProperty("status").GetString() is "Done" or "Failed") return last;
            await Task.Delay(50);
        }
        return null;
    }

    [Fact]
    public async Task CMA_02_CMA_07_CMA_09_an_analysis_proposes_rename_normalise_reclassify_without_sending_anything_sensitive()
    {
        api.Items =
        [
            Item(1, "srvpaie1", "Server", os: "Win2019 std", description: "Paie, joignable en 10.1.2.3, série SN-7781-AX.", ip: "10.1.2.3", serial: "SN-7781-AX"),
            Item(2, "Serveur paie prod", "Other", os: "Windows Server 2019 Standard"),
            Item(3, "base-paie", "Database"),
            Item(4, "srv-usine-07", "Server", perimeter: 8),   // from another perimeter: never sent (CMA-07)
        ];
        api.Naming = [new { ciType = "Server", description = "SRV-<RÔLE>-<NN>, en majuscules", examples = new[] { "SRV-PAIE-01", "SRV-MAIL-02" } }];
        api.Replies["rename"] = """{ "proposals": [ { "ci": 1, "name": "SRV-PAIE-01", "reason": "Convention des serveurs." }, { "ci": 3, "name": "BDD-PAIE", "reason": "Hors du lot." } ] }""";
        api.Replies["normalize"] = """
            { "proposals": [ { "ci": 1, "field": "operatingSystem", "value": "Windows Server 2019 Standard", "reason": "Écriture normalisée." },
              { "ci": 2, "field": "operatingSystem", "value": "Windows Server 2019 Standard", "reason": "Déjà ainsi : ignoré." },
              { "ci": 99, "field": "model", "value": "DL380", "reason": "Inconnu." } ] }
            """;
        api.Replies["reclassify"] = """{ "proposals": [ { "ci": 2, "type": "Server", "reason": "Un serveur, d'après son nom et son système." } ] }""";
        Analysis(501, ["rename", "normalize", "reclassify"]);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(501);
        Assert.NotNull(report);
        Assert.Equal(("Done", 3, 2), (report!.Value.GetProperty("status").GetString(), report.Value.GetProperty("proposalCount").GetInt32(),
            report.Value.GetProperty("rejectedCount").GetInt32()));
        Assert.Equal("In progress", api.Reports.First(r => r.Id == 501).Report.GetProperty("status").GetString());

        var proposals = api.Proposals.Where(p => p.GetProperty("feature").GetString() == "assisted-cmdb")
            .Select(p => (p.GetProperty("targetType").GetString(), p.GetProperty("targetId").GetInt32(), p.GetProperty("field").GetString(), p.GetProperty("after").GetString()))
            .ToList();
        Assert.Equal([("ci", 1, "title", "SRV-PAIE-01"), ("ci", 1, "operatingSystem", "Windows Server 2019 Standard"), ("ci", 2, "ciType", "Server")], proposals);

        // CMA-07: neither address nor serial number in clear, no CI from another perimeter; Rename sees only the types that have a convention.
        var requests = api.ModelRequests.Select(r => (Task: r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString(),
            User: r.GetProperty("messages")[1].GetProperty("content").GetString()!)).ToList();
        Assert.Equal(["rename", "normalize", "reclassify"], requests.Select(r => r.Task));
        foreach (var (_, user) in requests)
            foreach (var secret in new[] { "10.1.2.3", "SN-7781-AX", "hery.rakoto", "srv-usine-07" }) Assert.DoesNotContain(secret, user);
        Assert.DoesNotContain("base-paie", requests[0].User);
        Assert.Contains("SRV-PAIE-01", api.ModelRequests.First().GetProperty("messages")[0].GetProperty("content").GetString());   // the convention
    }

    [Fact]
    public async Task CMA_06_Merge_submits_only_the_candidate_pairs_never_a_rejected_pair_and_delivers_the_merge()
    {
        api.Items =
        [
            Item(21, "srvpaie1", "Server", ip: "10.1.2.3"),
            Item(22, "SRV-PAIE-01", "Server"),
            Item(23, "Serveur paie prod", "Server"),
            Item(24, "SRV-MAIL-01", "Server"),   // without a candidate pair: never sent
        ];
        api.Declined = [[22, 23]];
        api.Replies["merge"] = """
            { "proposals": [ { "keep": 22, "duplicate": 21, "reason": "Même serveur de paie." },
              { "keep": 22, "duplicate": 24, "reason": "Paire non soumise." } ] }
            """;
        Analysis(504, ["merge"]);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(504);
        Assert.NotNull(report);
        Assert.Equal(("Done", 1, 1), (report!.Value.GetProperty("status").GetString(), report.Value.GetProperty("proposalCount").GetInt32(),
            report.Value.GetProperty("rejectedCount").GetInt32()));
        var merge = Assert.Single(api.Proposals, p => p.GetProperty("field").GetString() == "merge");
        Assert.Equal((21, "22"), (merge.GetProperty("targetId").GetInt32(), merge.GetProperty("after").GetString()));

        // A single request: the pairs 21-22 and 21-23; neither the rejected pair 22-23, nor SRV-MAIL-01, nor the address in clear.
        var request = Assert.Single(api.ModelRequests, r => r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString() == "merge");
        var pairs = JsonDocument.Parse(request.GetProperty("messages")[1].GetProperty("content").GetString()!).RootElement;
        Assert.Equal([(21, 22), (21, 23)], pairs.EnumerateArray()
            .Select(p => (p.GetProperty("a").GetProperty("id").GetInt32(), p.GetProperty("b").GetProperty("id").GetInt32())));
        foreach (var absent in new[] { "SRV-MAIL-01", "10.1.2.3" }) Assert.DoesNotContain(absent, request.GetProperty("messages")[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task CMA_02_Link_and_Criticality_deliver_an_oriented_relationship_and_the_criticality_of_an_application()
    {
        var app = Item(31, "APP-PAIE", "Application", description: "Lit ses données dans BDD-PAIE.");
        api.Items = [app, Item(32, "BDD-PAIE", "Database"), Item(33, "SRV-WEB", "Server", description: "Serveur web, sans dépendance.")];
        api.Replies["relate"] = """{ "proposals": [ { "source": 31, "target": 32, "relation": "Depends on", "reason": "La description cite la base." } ] }""";
        api.Replies["criticality"] = """{ "proposals": [ { "ci": 31, "criticality": "Vital", "reason": "La paie arrête l'activité." } ] }""";
        Analysis(505, ["relate", "criticality"]);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(505);
        Assert.NotNull(report);
        Assert.Equal(("Done", 2, 0), (report!.Value.GetProperty("status").GetString(), report.Value.GetProperty("proposalCount").GetInt32(),
            report.Value.GetProperty("rejectedCount").GetInt32()));
        var mine = api.Proposals.Where(p => p.GetProperty("targetId").GetInt32() == 31)
            .Select(p => (p.GetProperty("field").GetString(), p.GetProperty("after").GetString())).ToList();
        Assert.Equal([("criticality", "Vital"), ("relation", "32|Depends on")], mine);
        // Link submits only the source that cites another CI; Criticality, only the application without a criticality.
        var relate = Assert.Single(api.ModelRequests, r => r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString() == "relate");
        Assert.DoesNotContain("SRV-WEB", relate.GetProperty("messages")[1].GetProperty("content").GetString());
        var critical = Assert.Single(api.ModelRequests, r => r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString() == "criticality");
        Assert.Equal([31], JsonDocument.Parse(critical.GetProperty("messages")[1].GetProperty("content").GetString()!).RootElement.EnumerateArray()
            .Select(c => c.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task CMA_08_at_the_end_of_a_discovery_the_assets_left_in_the_staging_area_receive_a_candidate_CI_or_a_type()
    {
        api.Items = [Item(41, "srvweb1", "Server"), Item(42, "Paie", "Application")];
        api.StagingRead = new
        {
            job = new { id = 61, perimeterId = 7, assistedCmdb = true, lastStatus = "Succeeded" },
            assets = new object[]
            {
                new { id = 71, perimeterId = 7, status = "To reconcile", hostname = "srvweb1.siege.local", ipAddress = "10.9.0.7", detectedType = "Server", inDirectory = true },
                new { id = 72, perimeterId = 7, status = "To reconcile", hostname = "imp-rdc", ipAddress = "10.9.0.8", detectedType = "Other", inDirectory = false },
            },
        };
        api.Replies["staging"] = """
            { "proposals": [ { "asset": 71, "ci": 41, "type": "Server", "reason": "Même nom d'hôte et même système." },
              { "asset": 72, "ci": 0, "type": "Workstation", "reason": "Ports d'impression ouverts." } ] }
            """;
        api.Events.Enqueue(new
        {
            id = Interlocked.Increment(ref eventId), type = "discovery.finished", entityType = "discovery-job", entityId = 61,
            perimeterId = 7, at = DateTime.UtcNow
        });

        using var container = Container();
        container.CreateClient();
        List<(int, string?, string?)> assets = [];
        for (var i = 0; i < 200 && assets.Count < 2; i++)
        {
            await Task.Delay(50);
            assets = api.Proposals.Where(p => p.GetProperty("targetType").GetString() == "asset")
                .Select(p => (p.GetProperty("targetId").GetInt32(), p.GetProperty("field").GetString(), p.GetProperty("after").GetString())).ToList();
        }
        Assert.Equal([(71, "matchedCiId", "41"), (72, "ciType", "Workstation")], assets);
        var request = Assert.Single(api.ModelRequests, r => r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString() == "staging");
        var user = request.GetProperty("messages")[1].GetProperty("content").GetString()!;
        foreach (var secret in new[] { "srvweb1", "10.9.0.7", "Paie" }) Assert.DoesNotContain(secret, user);   // nor the application, never a candidate
        api.StagingRead = null;
    }

    [Fact]
    public async Task OPT_28_a_failing_model_puts_the_analysis_in_failure_reason_given_and_a_finished_analysis_is_not_redone()
    {
        api.Items = [Item(11, "srvmail2", "Server", os: "W2k19")];
        api.Replies.Clear();   // the model answers 500
        Analysis(502, ["normalize"]);
        Analysis(503, ["normalize"], status: "Done");
        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(502);
        Assert.NotNull(report);
        Assert.Equal("Failed", report!.Value.GetProperty("status").GetString());
        Assert.Contains("HTTP 500", report.Value.GetProperty("reason").GetString());
        await Task.Delay(300);
        Assert.DoesNotContain(api.Reports, r => r.Id == 503);
    }
}

/// <summary>CMA-12 in the container: the Admin's settings read again for each analysis (separate fixture: it counts the requests to the model).</summary>
public class AssistedCmdbSettingsTests(FakeCmdbApi api) : IClassFixture<FakeCmdbApi>
{
    [Fact]
    public async Task CMA_12_a_withdrawn_task_is_not_handled_and_the_pairs_go_by_requests_of_the_set_size()
    {
        object Item(int id, string title) => new
        {
            id, perimeterId = 7, reference = $"CI-{id}", title, description = (string?)null, status = "In service", ciType = "Server",
            environment = "Production", operatingSystem = "W2k19", vendor = (string?)null, model = (string?)null, serialNumber = (string?)null,
            ipAddress = (string?)null, macAddress = (string?)null, ownerId = "hery.rakoto", outgoing = Array.Empty<object>(), incoming = Array.Empty<object>(),
        };
        api.Items = [Item(21, "srvpaie1"), Item(22, "SRV-PAIE-01"), Item(23, "Serveur paie prod")];
        api.Declined = [[22, 23]];
        api.Replies["normalize"] = """{ "proposals": [] }""";
        api.Replies["merge"] = """{ "proposals": [ { "keep": 22, "duplicate": 21, "reason": "Même serveur de paie." } ] }""";
        // Normalise withdrawn since the run; one pair per request.
        api.CmdbSettings = new { tasks = new[] { "rename", "merge" }, maxItems = 500, pairsPerRequest = 1, stagingHelp = true };
        api.Analyses[601] = new { id = 601, perimeterId = 7, tasks = new[] { "normalize", "merge" }, configurationItemIds = (int[]?)null, status = "Queued", itemCount = 3 };
        api.Events.Enqueue(new { id = 1L, type = "analysis.requested", entityType = "cmdb-analysis", entityId = 601, perimeterId = 7, at = DateTime.UtcNow });

        using var container = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Features:Token", FakeInternalApi.Token);
            b.UseSetting("Api:Url", api.Url);
            b.UseSetting("Events:PollMilliseconds", "50");
            b.UseSetting("Events:IdleMilliseconds", "100");
        });
        container.CreateClient();
        JsonElement report = default;
        for (var i = 0; i < 200; i++)
        {
            report = api.Reports.Where(r => r.Id == 601).Select(r => r.Report).LastOrDefault();
            if (report.ValueKind == JsonValueKind.Object && report.GetProperty("status").GetString() is "Done" or "Failed") break;
            await Task.Delay(50);
        }
        Assert.Equal("Done", report.GetProperty("status").GetString());
        // Two Merge requests, one pair each (21-22, 21-23); none for Normalise.
        var requests = api.ModelRequests.Select(r => (Task: r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString(),
            Pairs: JsonDocument.Parse(r.GetProperty("messages")[1].GetProperty("content").GetString()!).RootElement.GetArrayLength())).ToList();
        Assert.Equal([("merge", 1), ("merge", 1)], requests);
        var merge = Assert.Single(api.Proposals, p => p.GetProperty("field").GetString() == "merge");
        Assert.Equal((21, "22"), (merge.GetProperty("targetId").GetInt32(), merge.GetProperty("after").GetString()));
    }
}
