using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using SAloha.Features.AssistedDrafting;
using SAloha.Features.Host;
using SAloha.Features.LanguageModel;

namespace SAloha.Features.Tests;

/// <summary>RED-07 : faits du brouillon présents dans les sources, en fonctions pures.</summary>
public class FactsTests
{
    private const string Sources = """
        Major incident INC-2026-0041: Mail outage
        Timeline:
        - 07/12/2026 08:12 — creation of INC-2026-0041 (status New)
        - 07/12/2026 09:47 — status In progress → Resolved
        Child incidents: 14 (Mail)
        Description: mail down since 8 am.
        """;

    [Theory]
    [InlineData("Restored on 07/12/2026 09:47; 14 child incidents (INC-2026-0041).")]
    [InlineData("Created at 08:12, on 07/12/2026.")]
    [InlineData("- 07/12/2026 08:12: creation.")]                          // un deux-points après l'heure n'est pas des secondes
    [InlineData("Restored on 07/12/2026 at 09:47.")]                   // « at » entre la date et l'heure
    [InlineData("The user ACCOUNT_12 restarted the service.")]   // un jeton n'est pas un nombre (contrôlé par le connecteur)
    [InlineData("Down since 8 am, restored on 07/12/2026 09:47.")]   // autre forme écrite ainsi dans les sources
    [InlineData("2 declared major incidents, 14 child incidents.")]   // « declared » n'est pas un mois
    public void RED_07_un_brouillon_dont_les_faits_figurent_dans_les_sources_passe(string draft) => Assert.Null(Facts.Missing(draft, Sources));

    [Theory]
    [InlineData("Restored on 07/12/2026 10:05.", "date and time")]              // heure de rétablissement absente de l'historique
    [InlineData("Restored around 9 am.", "HH:mm format")]                       // autre forme : absente
    [InlineData("Incident of 7 December.", "HH:mm format")]
    [InlineData("Incident of December 7th.", "HH:mm format")]
    [InlineData("See INC-2026-0099.", "reference")]
    [InlineData("Restored at 09:48.", "(time)")]                                // à la minute près
    [InlineData("- 07/12/2026 11:30: restored.", "date and time")]
    [InlineData("27 child incidents.", "number")]
    [InlineData("On 2026-12-07, outage.", "HH:mm format")]
    // #540 : jour, mois ou heure à un chiffre ; toute occurrence d'une autre forme ; « heures » ; fait pris dans un autre.
    [InlineData("Restored on 8/12/2026 at 8:47.", "HH:mm format")]
    [InlineData("Restored at 9:12.", "HH:mm format")]
    [InlineData("Restored at 8:12.", "HH:mm format")]                          // « 8:12 » n'est pas « 08:12 »
    [InlineData("Down since 8 am, restored around 12 pm.", "HH:mm format")]   // la première forme est dans les sources, pas la seconde
    [InlineData("Restored around 9 o'clock.", "HH:mm format")]
    [InlineData("Restored after 9 hours.", "HH:mm format")]
    [InlineData("See INC-2026-004.", "reference")]                              // pas « INC-2026-0041 »
    public void RED_07_un_fait_absent_des_sources_ecarte_le_brouillon(string draft, string kind)
    {
        var missing = Facts.Missing(draft, Sources);
        Assert.NotNull(missing);
        Assert.Contains(kind, missing);
    }
}

/// <summary>RED-05, RED-08 : sources envoyées et lecture du brouillon, en fonctions pures.</summary>
public class DraftingSourcesTests
{
    private static DraftIncident Incident(int id = 42, string? description = "No printing at all since 8 am.", bool major = false, string? service = "Printing") =>
        new(id, 7, $"INC-2026-00{id}", "Printing blocked", description, "Resolved", "Medium", "Office", service, major,
            "Spooler restarted on srv-print-01.corp.local (10.1.2.3).", "Fix applied", null, "fara.rasoa", "Fara Rasoa", "lova.rabe", "Lova Rabe",
            "lova.rabe", "Lova Rabe", new DateTime(2026, 12, 7, 7, 0, 0, DateTimeKind.Utc));

    private static DraftComment Comment(int id, string body, string visibility = "Public", int minutes = 0) =>
        new(id, visibility, body, "fara.rasoa", "Fara Rasoa", new DateTime(2026, 12, 7, 8, minutes, 0, DateTimeKind.Utc));

    [Fact]
    public void RED_05_article_les_derniers_commentaires_bornes_chacun_et_en_tout_notes_de_travail_marquees()
    {
        var comments = Enumerable.Range(1, 25).Select(i => Comment(i, $"Comment {i} " + new string('x', 600), minutes: i)).ToList();
        comments.Add(Comment(30, "Driver reinstalled; write to lova.rabe@example.com.", "Note", 59));
        var pseudo = new Pseudonymizer();
        var sources = DraftingSources.Article(Incident(), comments, new DraftingLimits(Comments: 20, CommentChars: 300, CommentsChars: 2000), pseudo);

        Assert.True(sources.WorkNotes);
        Assert.Contains("[work note] Driver reinstalled", sources.Text);
        // 2 000 caractères en tout, 300 chacun : la note et les six commentaires les plus récents, du plus ancien au plus récent.
        Assert.DoesNotContain("Comment 19 ", sources.Text);
        Assert.Contains("Comment 20 ", sources.Text);
        Assert.True(sources.Text.IndexOf("Comment 20 ", StringComparison.Ordinal) < sources.Text.IndexOf("Comment 25 ", StringComparison.Ordinal));
        Assert.Contains("[…]", sources.Text);
        // OPT-24 : comptes, noms des personnes, courriels, hôtes et adresses ne partent pas en clair.
        var sent = pseudo.Apply(sources.Text);
        foreach (var secret in new[] { "fara.rasoa", "Fara Rasoa", "lova.rabe", "srv-print-01.corp.local", "10.1.2.3" }) Assert.DoesNotContain(secret, sent);
        Assert.Equal(new CitedRef("incident", 42), sources.Records["INC-2026-0042"]);
    }

    [Fact]
    public void RED_05_revue_chronologie_datee_dans_le_fuseau_de_l_organisation_enfants_et_rattachements()
    {
        var major = Incident(41, major: true, service: "Mail");
        var child = Incident(43, service: "Network") with { ParentId = 41 };
        DateTime At(int h, int m) => new(2026, 12, 7, h, m, 0, DateTimeKind.Utc);
        var history = new List<DraftHistoryEntry>
        {
            new(1, "Creation", null, null, "New", "u", "U", At(7, 12)),
            new(2, "Modification", "isMajor", "False", "True", "u", "U", At(7, 20)),
            new(3, "Modification", "category", "a", "b", "u", "U", At(7, 25)),   // hors de la chronologie
            new(4, "Transition", "status", "New", "Resolved", "u", "U", At(8, 47)),
        };
        var zone = DraftingSources.Zone("Europe/Paris");
        var sources = DraftingSources.Review(new DraftProblem(3, 7, "PRB-2026-0003", "Mail outages", "", "To do"),
            [new DraftingSources.Major(major, history, [child], new Dictionary<int, DateTime> { [43] = At(7, 31) }, [])],
            new DraftingLimits(), zone, new Pseudonymizer());

        Assert.Contains("Europe/Paris time zone", sources.Text);
        Assert.Contains("- 07/12/2026 08:12 — creation of INC-2026-0041 (status New)", sources.Text);
        Assert.Contains("- 07/12/2026 08:20 — declared a major incident", sources.Text);
        Assert.Contains("- 07/12/2026 08:31 — attachment of INC-2026-0043 (Network)", sources.Text);
        Assert.Contains("- 07/12/2026 09:47 — status New → Resolved", sources.Text);
        Assert.DoesNotContain("category", sources.Text);
        Assert.Contains("Child incidents: 1 (Network)", sources.Text);
        Assert.Equal(["PRB-2026-0003", "INC-2026-0041", "INC-2026-0043"], sources.Records.Keys);
        Assert.Equal(1, sources.MajorIncidents);
    }

    [Fact]
    public void RED_08_article_sans_compte_ni_courriel_retablis_hotes_signales_avec_le_perimetre_et_notes_de_travail()
    {
        var pseudo = new Pseudonymizer();
        var sources = DraftingSources.Article(Incident(), [Comment(1, "Seen with fara.rasoa", "Note")], new DraftingLimits(), pseudo);
        pseudo.Apply(sources.Text);
        var host = pseudo.Tokens.Single(t => t.Value == "srv-print-01.corp.local").Key;
        var account = pseudo.Tokens.First(t => t.Value == "fara.rasoa").Key;
        pseudo.Hold(Pseudonymizer.Account, Pseudonymizer.Mail);
        var output = JsonSerializer.SerializeToElement(new
        {
            type = "Solution", title = "Printing blocked", summary = $"{account} could no longer print.",
            content = pseudo.Restore($"1. Connect to {host}.\n2. Restart the spooler."), keywords = new[] { "printing" },
            references = new[] { "INC-2026-0042" },
        });
        var draft = DraftingTasks.Read(DraftingTasks.Article, output, pseudo, sources, "Factory");
        var article = JsonDocument.Parse(draft.Value).RootElement;
        Assert.Equal("the user could no longer print.", article.GetProperty("summary").GetString());
        Assert.Contains("srv-print-01.corp.local", article.GetProperty("content").GetString());
        Assert.Equal(["type", "title", "summary", "content", "keywords"], article.EnumerateObject().Select(p => p.Name));
        Assert.Equal("This draft quotes 1 host name of the Factory perimeter; once published, the article will be read by the whole organisation.\n"
            + "This draft relies on work notes; once published, the article will be read by the whole organisation.", draft.Reasons);
        Assert.Equal([new CitedRef("incident", 42)], draft.Cited);
    }

    [Fact]
    public void RED_08_un_compte_declare_ne_decoupe_pas_les_mots_de_l_article()
    {
        // #541 : le compte « admin » de l'auteur ne devient pas « ACCOUNT_1istrateur » dans le titre.
        var pseudo = new Pseudonymizer();
        var incident = Incident(description: "Administrator rights lost, reported by admin.") with { Title = "Administrator rights lost", CreatedBy = "admin" };
        var sources = DraftingSources.Article(incident, [], new DraftingLimits(), pseudo);
        var sent = pseudo.Apply(sources.Text);
        Assert.Contains("Title: Administrator rights lost", sent);
        Assert.Contains("reported by ACCOUNT_", sent);
        Assert.DoesNotMatch(@"ACCOUNT_\d+\w|\wACCOUNT_", sent);
    }

    [Fact]
    public void RED_01_RED_06_une_revue_sans_ses_quatre_parties_ou_dans_le_desordre_est_non_conforme()
    {
        var sources = new DraftSources("Problem PRB-2026-0003", new Dictionary<string, CitedRef>(), false);
        var task = DraftingTasks.Task(DraftingTasks.Review, sources);
        JsonElement Out(string text) => JsonSerializer.SerializeToElement(new { review = text, references = Array.Empty<string>() });
        var ordered = string.Join("\n\n", DraftingTasks.ReviewParts.Select(p => $"{p}\n\nText."));
        Assert.Null(task.Check!(Out(ordered)));
        Assert.Contains("Leads", task.Check!(Out(ordered.Replace("### Leads for the analysis", "### Next"))));
        Assert.Contains("out of order", task.Check!(Out(string.Join("\n\n", DraftingTasks.ReviewParts.Reverse()))));
        Assert.True(task.Priority);
        Assert.Null(SchemaCheck.Error(Out(ordered), DraftingTasks.ReviewSchema));
    }
}

/// <summary>RED-04, OPT-28 : une requête qu'un utilisateur attend passe avant les lots suivants d'une analyse de fond.</summary>
public class ModelGateTests
{
    [Fact]
    public async Task RED_04_la_demande_d_un_utilisateur_passe_avant_le_lot_suivant_d_une_analyse()
    {
        var gate = new ModelGate();
        var order = new ConcurrentQueue<string>();
        var first = await gate.EnterAsync(false, CancellationToken.None);   // un lot d'analyse en cours
        var nextBatch = Task.Run(async () => { using (await gate.EnterAsync(false, CancellationToken.None)) order.Enqueue("lot suivant"); });
        while (gate.Waiting.Normal == 0) await Task.Delay(5);
        var draft = Task.Run(async () => { using (await gate.EnterAsync(true, CancellationToken.None)) order.Enqueue("brouillon"); });
        while (gate.Waiting.Urgent == 0) await Task.Delay(5);
        first.Dispose();
        await Task.WhenAll(nextBatch, draft);
        Assert.Equal(["brouillon", "lot suivant"], order);

        // Une attente annulée quitte la file sans prendre le modèle.
        var held = await gate.EnterAsync(false, CancellationToken.None);
        using var cancel = new CancellationTokenSource();
        var waiting = gate.EnterAsync(true, cancel.Token);
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        Assert.Equal((0, 0), gate.Waiting);
        held.Dispose();
        using (await gate.EnterAsync(false, CancellationToken.None)) { }
    }
}

/// <summary>Faux port interne de l'API et faux modèle, pour la rédaction assistée de bout en bout.</summary>
public sealed class FakeDraftingApi : IAsyncLifetime
{
    private WebApplication app = null!;
    public string Url { get; private set; } = "";
    public readonly ConcurrentQueue<object> Events = new();
    /// <summary>Demandes servies ; leur statut suit les comptes rendus, et une demande finie répond 409, comme l'API.</summary>
    public readonly ConcurrentDictionary<int, Dictionary<string, object?>> Requests = new();
    public readonly ConcurrentDictionary<string, object> Records = new();
    public readonly ConcurrentDictionary<string, object> Comments = new();
    public readonly ConcurrentDictionary<string, object> Histories = new();
    public readonly ConcurrentQueue<(int Id, JsonElement Report)> Reports = new();
    public readonly ConcurrentQueue<JsonElement> Proposals = new();
    public readonly ConcurrentQueue<JsonElement> ModelRequests = new();
    /// <summary>RED-08 : comptes de l'annuaire (casse ignorée) ; un nom qui contient « annuaire.hs » rend l'annuaire injoignable (503).</summary>
    public readonly ConcurrentDictionary<string, bool> DirectoryAccounts = new(StringComparer.OrdinalIgnoreCase);
    public readonly ConcurrentQueue<string[]> AccountQueries = new();
    /// <summary>Réponses du modèle tour à tour ; vide : panne (500).</summary>
    public readonly ConcurrentQueue<string> Replies = new();
    /// <summary>RED-12 : un vrai modèle (adresse terminée par /v1, nom, délai) à la place du faux ; null : le faux.</summary>
    public volatile string? ModelUrl;
    public volatile string ModelName = "qwen2.5:7b";
    public volatile int ModelTimeoutSeconds = 30;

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
        app.MapGet("/internal/assisted-drafting/requests/{id:int}", (int id) =>
        {
            if (!Requests.TryGetValue(id, out var r)) return Results.NotFound();
            lock (r) return r["status"] is "Requested" or "In progress" ? Results.Json(r) : Results.StatusCode(409);
        });
        app.MapPost("/internal/assisted-drafting/requests/{id:int}", async (int id, HttpContext c) =>
        {
            var report = await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body);
            Reports.Enqueue((id, report));
            if (Requests.TryGetValue(id, out var r)) lock (r) r["status"] = report.GetProperty("status").GetString();
            return Results.Json(new { id });
        });
        app.MapGet("/internal/assisted-drafting/requests/{id:int}/records/{type}/{record:int}", (string type, int record) =>
            Records.TryGetValue($"{type}/{record}", out var r) ? Results.Json(r) : Results.NotFound());
        app.MapGet("/internal/assisted-drafting/requests/{id:int}/records/{type}/{record:int}/comments", (string type, int record) =>
            Results.Json(new { comments = Comments.GetValueOrDefault($"{type}/{record}") ?? Array.Empty<object>() }));
        app.MapGet("/internal/assisted-drafting/requests/{id:int}/records/{type}/{record:int}/history", (string type, int record) =>
            Results.Json(Histories.GetValueOrDefault($"{type}/{record}") ?? Array.Empty<object>()));
        app.MapPost("/internal/assisted-drafting/requests/{id:int}/accounts", async (HttpContext c) =>
        {
            var names = (await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body)).GetProperty("names").EnumerateArray().Select(n => n.GetString()!).ToArray();
            AccountQueries.Enqueue(names);
            return names.Any(n => n.Contains("directory.down")) ? Results.StatusCode(503)
                : Results.Json(new { accounts = names.Where(DirectoryAccounts.ContainsKey).ToArray() });
        });
        app.MapGet("/internal/features/assisted-drafting/settings", () => Results.NotFound());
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
        app.MapPost("/internal/language-model/calls", () => Results.Json(new { id = 1 }, statusCode: 201));
        app.MapPost("/v1/chat/completions", async (HttpContext c) =>
        {
            ModelRequests.Enqueue(await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body));
            return Replies.TryDequeue(out var content)
                ? Results.Json(new { choices = new[] { new { message = new { role = "assistant", content } } } })
                : Results.StatusCode(500);
        });
        await app.StartAsync();
        Url = app.Urls.Single();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();
}

/// <summary>Rédaction assistée de bout en bout dans le conteneur (RED-03 à RED-08).</summary>
public class AssistedDraftingTests(FakeDraftingApi api) : IClassFixture<FakeDraftingApi>
{
    private static long eventId;

    private WebApplicationFactory<Program> Container() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseSetting("Features:Token", FakeInternalApi.Token);
        b.UseSetting("Api:Url", api.Url);
        b.UseSetting("Events:PollMilliseconds", "50");
        b.UseSetting("Events:IdleMilliseconds", "100");
    });

    private static object Incident(int id, bool major = false, int? parent = null, string service = "Mail",
        string resolution = "SMTP relay restarted on mail-01.corp.local.") => new
        {
            id, perimeterId = 7, reference = $"INC-2026-{id:0000}", title = $"Mail outage {id}", description = "No email sent any more.",
            status = "Resolved", impact = "High", category = "Mail", affectedService = service, isMajor = major,
            resolution, resolutionCode = "Fix applied", parentId = parent,
            ownerId = "fara.rasoa", ownerDisplayName = "Fara Rasoa", callerId = "lova.rabe", callerDisplayName = "Lova Rabe", createdBy = "lova.rabe",
            createdByDisplayName = "Lova Rabe", createdAt = DateTime.UtcNow,
        };

    private void Request(int id, string task, string type, int target)
    {
        api.Requests[id] = new()
        {
            ["id"] = id, ["task"] = task, ["targetType"] = type, ["targetId"] = target, ["perimeterId"] = 7, ["perimeterName"] = "Headquarters",
            ["status"] = "Requested", ["requestedAt"] = DateTime.UtcNow, ["timeZone"] = "Europe/Paris",
            ["limits"] = new { comments = 20, commentChars = 1000, commentsChars = 8000 },
        };
        api.Events.Enqueue(new
        {
            id = Interlocked.Increment(ref eventId), type = "drafting.requested", entityType = "drafting-request", entityId = id,
            perimeterId = 7, at = DateTime.UtcNow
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
    public async Task RED_04_RED_05_RED_08_un_brouillon_d_article_part_pseudonymise_en_priorite_et_revient_avec_sa_demande()
    {
        api.Records["incident/401"] = new { incident = Incident(401), childIds = Array.Empty<int>(), links = Array.Empty<object>() };
        api.Comments["incident/401"] = new object[]
        {
            new { id = 1, visibility = "Note", body = "Lova Rabe receives nothing any more; write to lova.rabe@example.com once restored.", author = "fara.rasoa", authorDisplayName = "Fara Rasoa", createdAt = DateTime.UtcNow },
        };
        // Premier essai : une heure absente des sources (écarté, compté « fait ») ; second : conforme, avec le jeton de l'utilisateur.
        api.Replies.Enqueue("""{ "type": "Solution", "title": "Mail outage", "summary": "Restored at 10:05.", "content": "Restart the relay.", "keywords": [], "references": [] }""");
        api.Replies.Enqueue("""{ "type": "Solution", "title": "No email sent any more", "summary": "ACCOUNT_1 received nothing any more.", "content": "1. Connect to HOST_1.\n2. Restart the SMTP relay.", "keywords": ["mail", "SMTP"], "references": ["INC-2026-0401"] }""");
        Request(901, "article", "incident", 401);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(901);
        Assert.NotNull(report);
        Assert.Equal(("Done", 0, 1), (report!.Value.GetProperty("status").GetString(), report.Value.GetProperty("discardedSchema").GetInt32(),
            report.Value.GetProperty("discardedFacts").GetInt32()));
        Assert.Equal("In progress", api.Reports.First(r => r.Id == 901).Report.GetProperty("status").GetString());

        var proposal = Assert.Single(api.Proposals, p => p.GetProperty("requestId").GetInt32() == 901);
        Assert.Equal(("assisted-drafting", "incident", 401, "article"), (proposal.GetProperty("feature").GetString(), proposal.GetProperty("targetType").GetString(),
            proposal.GetProperty("targetId").GetInt32(), proposal.GetProperty("field").GetString()));
        var article = JsonDocument.Parse(proposal.GetProperty("after").GetString()!).RootElement;
        Assert.Equal("the user received nothing any more.", article.GetProperty("summary").GetString());
        Assert.Contains("mail-01.corp.local", article.GetProperty("content").GetString());
        Assert.Contains("1 host name of the Headquarters perimeter", proposal.GetProperty("reasons").GetString());
        Assert.Contains("work notes", proposal.GetProperty("reasons").GetString());
        Assert.Equal(401, proposal.GetProperty("cited")[0].GetProperty("id").GetInt32());

        // OPT-24 : ni compte, ni nom, ni courriel, ni hôte en clair ; consignes de l'article.
        foreach (var r in api.ModelRequests)
        {
            var user = r.GetProperty("messages")[1].GetProperty("content").GetString()!;
            foreach (var secret in new[] { "lova.rabe", "Lova Rabe", "fara.rasoa", "mail-01.corp.local", "example.com" }) Assert.DoesNotContain(secret, user);
            Assert.Equal("article", r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString());
        }
    }

    [Fact]
    public async Task RED_03_RED_07_la_revue_ne_lit_que_les_majeurs_visibles_et_echoue_apres_deux_faits_absents()
    {
        api.Records["problem/402"] = new
        {
            problem = new { id = 402, perimeterId = 7, reference = "PRB-2026-0402", title = "Mail outages", description = "", status = "To do" },
            links = new object[]
            {
                new { type = "incident", id = 403, reference = "INC-2026-0403", title = "Majeur", status = "Resolved" },
                new { type = "incident", id = 404, reference = "INC-2026-0404", title = "Pas majeur", status = "Resolved" },
            },
        };
        api.Records["incident/403"] = new { incident = Incident(403, major: true), childIds = new[] { 405 }, links = Array.Empty<object>() };
        api.Records["incident/404"] = new { incident = Incident(404), childIds = Array.Empty<int>(), links = Array.Empty<object>() };
        api.Records["incident/405"] = new { incident = Incident(405, parent: 403, service: "Network"), childIds = Array.Empty<int>(), links = Array.Empty<object>() };
        api.Histories["incident/403"] = new object[]
        {
            new { id = 1, action = "Creation", field = (string?)null, oldValue = (string?)null, newValue = "New", author = "u", authorDisplayName = "U",
                at = new DateTime(2026, 12, 7, 7, 12, 0, DateTimeKind.Utc) },
        };
        // Le rattachement, comme l'API le trace (INC-16) : champ « incident parent », références de l'ancien et du nouveau parent.
        api.Histories["incident/405"] = new object[]
        {
            new { id = 2, action = "Modification", field = DraftingSources.ParentField, oldValue = (string?)null, newValue = "INC-2026-0403", author = "u",
                authorDisplayName = "U", at = new DateTime(2026, 12, 7, 7, 31, 0, DateTimeKind.Utc) },
        };
        var review = """{ "review": "### Symptoms and impact\n\nMail down.\n\n### Timeline\n\n- 07/12/2026 08:12: creation.\n- 07/12/2026 11:30: restored.\n\n### Recovery\n\nRelay restarted.\n\n### Leads for the analysis\n\nWhy the relay?", "references": ["INC-2026-0403"] }""";
        api.Replies.Enqueue(review);
        api.Replies.Enqueue(review);
        Request(902, "review", "problem", 402);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(902);
        Assert.NotNull(report);
        Assert.Equal(("Failed", 2), (report!.Value.GetProperty("status").GetString(), report.Value.GetProperty("discardedFacts").GetInt32()));
        Assert.Contains("11:30", report.Value.GetProperty("reason").GetString());
        Assert.DoesNotContain(api.Proposals, p => p.GetProperty("requestId").GetInt32() == 902);

        // Seul le majeur et son enfant partent, avec la chronologie à l'heure de Paris ; l'incident non majeur n'entre pas.
        var user = api.ModelRequests.Last().GetProperty("messages")[1].GetProperty("content").GetString()!;
        Assert.Contains("INC-2026-0403", user);
        Assert.Contains("07/12/2026 08:12", user);
        Assert.Contains("07/12/2026 08:31 — attachment of INC-2026-0405 (Network)", user);
        Assert.Contains("Child incidents: 1 (Network)", user);
        Assert.DoesNotContain("INC-2026-0404", user);
    }

    [Fact]
    public async Task RED_08_un_compte_prenom_nom_de_l_annuaire_n_est_jamais_retabli_dans_l_article()
    {
        // #541 : « rivo.andria », ni auteur, ni demandeur, ni responsable, n'est pas pris pour un nom d'hôte : l'annuaire le connaît.
        api.DirectoryAccounts["rivo.andria"] = true;
        api.Records["incident/407"] = new
        {
            incident = Incident(407, resolution: "Account of rivo.andria unlocked in the directory; config.json reread."), childIds = Array.Empty<int>(),
            links = Array.Empty<object>(),
        };
        api.Replies.Enqueue("""{ "type": "Solution", "title": "Account locked", "summary": "ACCOUNT_1 could no longer log in.", "content": "1. Unlock the account of ACCOUNT_1 in the directory.", "keywords": ["directory"], "references": ["INC-2026-0407"] }""");
        Request(904, "article", "incident", 407);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(904);
        Assert.NotNull(report);
        Assert.Equal("Done", report!.Value.GetProperty("status").GetString());
        Assert.Contains(api.AccountQueries, q => q.SequenceEqual(["rivo.andria", "config.json"]));
        var user = api.ModelRequests.Last().GetProperty("messages")[1].GetProperty("content").GetString()!;
        Assert.DoesNotContain("rivo.andria", user);
        Assert.Contains("Account of ACCOUNT_1 unlocked", user);
        var proposal = Assert.Single(api.Proposals, p => p.GetProperty("requestId").GetInt32() == 904);
        var article = JsonDocument.Parse(proposal.GetProperty("after").GetString()!).RootElement;
        Assert.Equal("1. Unlock the account of the user in the directory.", article.GetProperty("content").GetString());
        Assert.DoesNotContain("host name", proposal.GetProperty("reasons").GetString());
    }

    [Fact]
    public async Task RED_08_annuaire_injoignable_l_article_ne_part_pas_au_modele()
    {
        api.Records["incident/408"] = new
        {
            incident = Incident(408, resolution: "Account of directory.down unlocked."), childIds = Array.Empty<int>(), links = Array.Empty<object>(),
        };
        var calls = api.ModelRequests.Count;
        Request(905, "article", "incident", 408);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(905);
        Assert.NotNull(report);
        Assert.Equal("Failed", report!.Value.GetProperty("status").GetString());
        Assert.Contains("Directory unreachable", report.Value.GetProperty("reason").GetString());
        Assert.Equal(calls, api.ModelRequests.Count);
    }

    [Fact]
    public async Task RED_04_modele_en_panne_la_demande_passe_en_echec_avec_son_motif()
    {
        api.Records["incident/406"] = new { incident = Incident(406), childIds = Array.Empty<int>(), links = Array.Empty<object>() };
        Request(903, "article", "incident", 406);   // aucune réponse prévue : le faux modèle répond 500

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(903);
        Assert.NotNull(report);
        Assert.Equal("Failed", report!.Value.GetProperty("status").GetString());
        Assert.Contains("500", report.Value.GetProperty("reason").GetString());
    }
}
