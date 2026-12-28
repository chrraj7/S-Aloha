using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Tafarina.Features.AssistedDrafting;
using Tafarina.Features.Host;
using Tafarina.Features.LanguageModel;

namespace Tafarina.Features.Tests;

/// <summary>RED-07 : faits du brouillon présents dans les sources, en fonctions pures.</summary>
public class FactsTests
{
    private const string Sources = """
        Incident majeur INC-2026-0041 : Messagerie coupée
        Chronologie :
        - 07/12/2026 08:12 — création de INC-2026-0041 (statut Nouveau)
        - 07/12/2026 09:47 — statut En cours → Résolu
        Incidents enfants : 14 (Messagerie)
        Description : messagerie coupée depuis 8 h.
        """;

    [Theory]
    [InlineData("Rétabli le 07/12/2026 09:47 ; 14 incidents enfants (INC-2026-0041).")]
    [InlineData("Création à 08:12, le 07/12/2026.")]
    [InlineData("L'utilisateur COMPTE_12 a relancé le service.")]   // un jeton n'est pas un nombre (contrôlé par le connecteur)
    [InlineData("Coupure depuis 8 h, rétablie le 07/12/2026 09:47.")]   // autre forme écrite ainsi dans les sources
    public void RED_07_un_brouillon_dont_les_faits_figurent_dans_les_sources_passe(string draft) => Assert.Null(Facts.Missing(draft, Sources));

    [Theory]
    [InlineData("Rétabli le 07/12/2026 10:05.", "date et heure")]               // heure de rétablissement absente de l'historique
    [InlineData("Rétabli vers 9 h.", "hors du format")]                         // autre forme : absente
    [InlineData("Incident du 7 décembre.", "hors du format")]
    [InlineData("Voir INC-2026-0099.", "référence")]
    [InlineData("Rétabli à 09:48.", "heure")]                                   // à la minute près
    [InlineData("27 incidents enfants.", "nombre")]
    [InlineData("Le 2026-12-07, coupure.", "hors du format")]
    // #540 : jour, mois ou heure à un chiffre ; toute occurrence d'une autre forme ; « heures » ; fait pris dans un autre.
    [InlineData("Rétabli le 8/12/2026 à 8:47.", "hors du format")]
    [InlineData("Rétabli à 9:12.", "hors du format")]
    [InlineData("Rétabli à 8:12.", "hors du format")]                          // « 8:12 » n'est pas « 08:12 »
    [InlineData("Coupure depuis 8 h, rétablie vers 12 h.", "hors du format")]   // la première forme est dans les sources, pas la seconde
    [InlineData("Rétabli vers 9 heures.", "hors du format")]
    [InlineData("Voir INC-2026-004.", "référence")]                             // pas « INC-2026-0041 »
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
    private static DraftIncident Incident(int id = 42, string? description = "Plus aucune impression depuis 8 h.", bool major = false, string? service = "Impression") =>
        new(id, 7, $"INC-2026-00{id}", "Impression bloquée", description, "Résolu", "Moyen", "Bureautique", service, major,
            "Spouleur redémarré sur srv-print-01.corp.local (10.1.2.3).", "Correctif appliqué", null, "fara.rasoa", "Fara Rasoa", "lova.rabe", "Lova Rabe",
            "lova.rabe", "Lova Rabe", new DateTime(2026, 12, 7, 7, 0, 0, DateTimeKind.Utc));

    private static DraftComment Comment(int id, string body, string visibility = "Public", int minutes = 0) =>
        new(id, visibility, body, "fara.rasoa", "Fara Rasoa", new DateTime(2026, 12, 7, 8, minutes, 0, DateTimeKind.Utc));

    [Fact]
    public void RED_05_article_les_derniers_commentaires_bornes_chacun_et_en_tout_notes_de_travail_marquees()
    {
        var comments = Enumerable.Range(1, 25).Select(i => Comment(i, $"Commentaire {i} " + new string('x', 600), minutes: i)).ToList();
        comments.Add(Comment(30, "Pilote réinstallé ; écrire à lova.rabe@exemple.fr.", "Note", 59));
        var pseudo = new Pseudonymizer();
        var sources = DraftingSources.Article(Incident(), comments, new DraftingLimits(Comments: 20, CommentChars: 300, CommentsChars: 2000), pseudo);

        Assert.True(sources.WorkNotes);
        Assert.Contains("[note de travail] Pilote réinstallé", sources.Text);
        // 2 000 caractères en tout, 300 chacun : la note et les six commentaires les plus récents, du plus ancien au plus récent.
        Assert.DoesNotContain("Commentaire 19 ", sources.Text);
        Assert.Contains("Commentaire 20 ", sources.Text);
        Assert.True(sources.Text.IndexOf("Commentaire 20 ", StringComparison.Ordinal) < sources.Text.IndexOf("Commentaire 25 ", StringComparison.Ordinal));
        Assert.Contains("[…]", sources.Text);
        // OPT-24 : comptes, noms des personnes, courriels, hôtes et adresses ne partent pas en clair.
        var sent = pseudo.Apply(sources.Text);
        foreach (var secret in new[] { "fara.rasoa", "Fara Rasoa", "lova.rabe", "srv-print-01.corp.local", "10.1.2.3" }) Assert.DoesNotContain(secret, sent);
        Assert.Equal(new CitedRef("incident", 42), sources.Records["INC-2026-0042"]);
    }

    [Fact]
    public void RED_05_revue_chronologie_datee_dans_le_fuseau_de_l_organisation_enfants_et_rattachements()
    {
        var major = Incident(41, major: true, service: "Messagerie");
        var child = Incident(43, service: "Réseau") with { ParentId = 41 };
        DateTime At(int h, int m) => new(2026, 12, 7, h, m, 0, DateTimeKind.Utc);
        var history = new List<DraftHistoryEntry>
        {
            new(1, "Création", null, null, "Nouveau", "u", "U", At(7, 12)),
            new(2, "Modification", "isMajor", "False", "True", "u", "U", At(7, 20)),
            new(3, "Modification", "category", "a", "b", "u", "U", At(7, 25)),   // hors de la chronologie
            new(4, "Transition", "status", "Nouveau", "Résolu", "u", "U", At(8, 47)),
        };
        var zone = DraftingSources.Zone("Europe/Paris");
        var sources = DraftingSources.Review(new DraftProblem(3, 7, "PRB-2026-0003", "Coupures de messagerie", "", "À faire"),
            [new DraftingSources.Major(major, history, [child], new Dictionary<int, DateTime> { [43] = At(7, 31) }, [])],
            new DraftingLimits(), zone, new Pseudonymizer());

        Assert.Contains("fuseau Europe/Paris", sources.Text);
        Assert.Contains("- 07/12/2026 08:12 — création de INC-2026-0041 (statut Nouveau)", sources.Text);
        Assert.Contains("- 07/12/2026 08:20 — déclaré incident majeur", sources.Text);
        Assert.Contains("- 07/12/2026 08:31 — rattachement de INC-2026-0043 (Réseau)", sources.Text);
        Assert.Contains("- 07/12/2026 09:47 — statut Nouveau → Résolu", sources.Text);
        Assert.DoesNotContain("category", sources.Text);
        Assert.Contains("Incidents enfants : 1 (Réseau)", sources.Text);
        Assert.Equal(["PRB-2026-0003", "INC-2026-0041", "INC-2026-0043"], sources.Records.Keys);
        Assert.Equal(1, sources.MajorIncidents);
    }

    [Fact]
    public void RED_08_article_sans_compte_ni_courriel_retablis_hotes_signales_avec_le_perimetre_et_notes_de_travail()
    {
        var pseudo = new Pseudonymizer();
        var sources = DraftingSources.Article(Incident(), [Comment(1, "Vu avec fara.rasoa", "Note")], new DraftingLimits(), pseudo);
        pseudo.Apply(sources.Text);
        var host = pseudo.Tokens.Single(t => t.Value == "srv-print-01.corp.local").Key;
        var account = pseudo.Tokens.First(t => t.Value == "fara.rasoa").Key;
        pseudo.Hold(Pseudonymizer.Account, Pseudonymizer.Mail);
        var output = JsonSerializer.SerializeToElement(new
        {
            type = "Solution", titre = "Impression bloquée", resume = $"{account} ne pouvait plus imprimer.",
            contenu = pseudo.Restore($"1. Se connecter à {host}.\n2. Redémarrer le spouleur."), mots_cles = new[] { "impression" },
            references = new[] { "INC-2026-0042" },
        });
        var draft = DraftingTasks.Read(DraftingTasks.Article, output, pseudo, sources, "Usine");
        var article = JsonDocument.Parse(draft.Value).RootElement;
        Assert.Equal("l'utilisateur ne pouvait plus imprimer.", article.GetProperty("summary").GetString());
        Assert.Contains("srv-print-01.corp.local", article.GetProperty("content").GetString());
        Assert.Equal(["type", "title", "summary", "content", "keywords"], article.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Ce brouillon cite 1 nom d'hôte du périmètre Usine ; publié, l'article sera lu par toute l'organisation.\n"
            + "Ce brouillon s'appuie sur des notes de travail ; publié, l'article sera lu par toute l'organisation.", draft.Reasons);
        Assert.Equal([new CitedRef("incident", 42)], draft.Cited);
    }

    [Fact]
    public void RED_08_un_compte_declare_ne_decoupe_pas_les_mots_de_l_article()
    {
        // #541 : le compte « admin » de l'auteur ne devient pas « COMPTE_1istrateur » dans le titre.
        var pseudo = new Pseudonymizer();
        var incident = Incident(description: "Droits administrateur perdus, signalé par admin.") with { Title = "Droits administrateur perdus", CreatedBy = "admin" };
        var sources = DraftingSources.Article(incident, [], new DraftingLimits(), pseudo);
        var sent = pseudo.Apply(sources.Text);
        Assert.Contains("Titre : Droits administrateur perdus", sent);
        Assert.Contains("signalé par COMPTE_", sent);
        Assert.DoesNotMatch(@"COMPTE_\d+\w|\wCOMPTE_", sent);
    }

    [Fact]
    public void RED_01_RED_06_une_revue_sans_ses_quatre_parties_ou_dans_le_desordre_est_non_conforme()
    {
        var sources = new DraftSources("Problème PRB-2026-0003", new Dictionary<string, CitedRef>(), false);
        var task = DraftingTasks.Task(DraftingTasks.Review, sources);
        JsonElement Out(string text) => JsonSerializer.SerializeToElement(new { revue = text, references = Array.Empty<string>() });
        var ordered = string.Join("\n\n", DraftingTasks.ReviewParts.Select(p => $"{p}\n\nTexte."));
        Assert.Null(task.Check!(Out(ordered)));
        Assert.Contains("Pistes", task.Check!(Out(ordered.Replace("### Pistes pour l'analyse", "### Suite"))));
        Assert.Contains("désordre", task.Check!(Out(string.Join("\n\n", DraftingTasks.ReviewParts.Reverse()))));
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
    /// <summary>SCM-50 : sources d'une demande sur un exercice, par demande ; absentes : 409, comme un exercice sorti de l'état voulu.</summary>
    public readonly ConcurrentDictionary<int, object> Exercises = new();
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
            lock (r) return r["status"] is "Demandée" or "En cours" ? Results.Json(r) : Results.StatusCode(409);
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
        app.MapGet("/internal/assisted-drafting/requests/{id:int}/exercise", (int id) =>
            Exercises.TryGetValue(id, out var sources) ? Results.Json(sources) : Results.StatusCode(409));
        app.MapPost("/internal/assisted-drafting/requests/{id:int}/accounts", async (HttpContext c) =>
        {
            var names = (await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body)).GetProperty("names").EnumerateArray().Select(n => n.GetString()!).ToArray();
            AccountQueries.Enqueue(names);
            return names.Any(n => n.Contains("annuaire.hs")) ? Results.StatusCode(503)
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
            enabled = true, location = "Dans le SI", url = ModelUrl ?? Url + "/v1", model = ModelName, key = (string?)null,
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

    private static object Incident(int id, bool major = false, int? parent = null, string service = "Messagerie",
        string resolution = "Relais SMTP redémarré sur mail-01.corp.local.") => new
        {
            id, perimeterId = 7, reference = $"INC-2026-{id:0000}", title = $"Messagerie coupée {id}", description = "Plus aucun courriel envoyé.",
            status = "Résolu", impact = "Élevé", category = "Messagerie", affectedService = service, isMajor = major,
            resolution, resolutionCode = "Correctif appliqué", parentId = parent,
            ownerId = "fara.rasoa", ownerDisplayName = "Fara Rasoa", callerId = "lova.rabe", callerDisplayName = "Lova Rabe", createdBy = "lova.rabe",
            createdByDisplayName = "Lova Rabe", createdAt = DateTime.UtcNow,
        };

    private void Request(int id, string task, string type, int target)
    {
        api.Requests[id] = new()
        {
            ["id"] = id, ["task"] = task, ["targetType"] = type, ["targetId"] = target, ["perimeterId"] = 7, ["perimeterName"] = "Siège",
            ["status"] = "Demandée", ["requestedAt"] = DateTime.UtcNow, ["timeZone"] = "Europe/Paris",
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
            if (last.ValueKind == JsonValueKind.Object && last.GetProperty("status").GetString() is "Terminée" or "En échec") return last;
            await Task.Delay(50);
        }
        return null;
    }

    [Fact]
    public async Task RED_04_RED_05_RED_08_un_brouillon_d_article_part_pseudonymise_en_priorite_et_revient_avec_sa_demande()
    {
        // L'API simulée est partagée par la classe et l'ordre des tests n'est pas garanti : ce test
        // part de files vides, pour ne lire ni la demande ni la réponse laissée par un autre.
        api.Events.Clear(); api.Replies.Clear(); api.ModelRequests.Clear(); api.Proposals.Clear();
        api.Records["incident/401"] = new { incident = Incident(401), childIds = Array.Empty<int>(), links = Array.Empty<object>() };
        api.Comments["incident/401"] = new object[]
        {
            new { id = 1, visibility = "Note", body = "Lova Rabe ne reçoit plus rien ; lui écrire à lova.rabe@exemple.fr une fois rétabli.", author = "fara.rasoa", authorDisplayName = "Fara Rasoa", createdAt = DateTime.UtcNow },
        };
        // Premier essai : une heure absente des sources (écarté, compté « fait ») ; second : conforme, avec le jeton de l'utilisateur.
        api.Replies.Enqueue("""{ "type": "Solution", "titre": "Messagerie coupée", "resume": "Rétablie à 10:05.", "contenu": "Redémarrer le relais.", "mots_cles": [], "references": [] }""");
        api.Replies.Enqueue("""{ "type": "Solution", "titre": "Plus aucun courriel envoyé", "resume": "COMPTE_1 ne recevait plus rien.", "contenu": "1. Se connecter à HOTE_1.\n2. Redémarrer le relais SMTP.", "mots_cles": ["messagerie", "SMTP"], "references": ["INC-2026-0401"] }""");
        Request(901, "article", "incident", 401);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(901);
        Assert.NotNull(report);
        Assert.Equal(("Terminée", 0, 1), (report!.Value.GetProperty("status").GetString(), report.Value.GetProperty("discardedSchema").GetInt32(),
            report.Value.GetProperty("discardedFacts").GetInt32()));
        Assert.Equal("En cours", api.Reports.First(r => r.Id == 901).Report.GetProperty("status").GetString());

        var proposal = Assert.Single(api.Proposals, p => p.GetProperty("requestId").GetInt32() == 901);
        Assert.Equal(("assisted-drafting", "incident", 401, "article"), (proposal.GetProperty("feature").GetString(), proposal.GetProperty("targetType").GetString(),
            proposal.GetProperty("targetId").GetInt32(), proposal.GetProperty("field").GetString()));
        var article = JsonDocument.Parse(proposal.GetProperty("after").GetString()!).RootElement;
        Assert.Equal("l'utilisateur ne recevait plus rien.", article.GetProperty("summary").GetString());
        Assert.Contains("mail-01.corp.local", article.GetProperty("content").GetString());
        Assert.Contains("1 nom d'hôte du périmètre Siège", proposal.GetProperty("reasons").GetString());
        Assert.Contains("notes de travail", proposal.GetProperty("reasons").GetString());
        Assert.Equal(401, proposal.GetProperty("cited")[0].GetProperty("id").GetInt32());

        // OPT-24 : ni compte, ni nom, ni courriel, ni hôte en clair ; consignes de l'article.
        foreach (var r in api.ModelRequests)
        {
            var user = r.GetProperty("messages")[1].GetProperty("content").GetString()!;
            foreach (var secret in new[] { "lova.rabe", "Lova Rabe", "fara.rasoa", "mail-01.corp.local", "exemple.fr" }) Assert.DoesNotContain(secret, user);
            Assert.Equal("article", r.GetProperty("response_format").GetProperty("json_schema").GetProperty("name").GetString());
        }
    }

    [Fact]
    public async Task RED_03_RED_07_la_revue_ne_lit_que_les_majeurs_visibles_et_echoue_apres_deux_faits_absents()
    {
        api.Records["problem/402"] = new
        {
            problem = new { id = 402, perimeterId = 7, reference = "PRB-2026-0402", title = "Coupures de messagerie", description = "", status = "À faire" },
            links = new object[]
            {
                new { type = "incident", id = 403, reference = "INC-2026-0403", title = "Majeur", status = "Résolu" },
                new { type = "incident", id = 404, reference = "INC-2026-0404", title = "Pas majeur", status = "Résolu" },
            },
        };
        api.Records["incident/403"] = new { incident = Incident(403, major: true), childIds = new[] { 405 }, links = Array.Empty<object>() };
        api.Records["incident/404"] = new { incident = Incident(404), childIds = Array.Empty<int>(), links = Array.Empty<object>() };
        api.Records["incident/405"] = new { incident = Incident(405, parent: 403, service: "Réseau"), childIds = Array.Empty<int>(), links = Array.Empty<object>() };
        api.Histories["incident/403"] = new object[]
        {
            new { id = 1, action = "Création", field = (string?)null, oldValue = (string?)null, newValue = "Nouveau", author = "u", authorDisplayName = "U",
                at = new DateTime(2026, 12, 7, 7, 12, 0, DateTimeKind.Utc) },
        };
        // Le rattachement, comme l'API le trace (INC-16) : champ « incident parent », références de l'ancien et du nouveau parent.
        api.Histories["incident/405"] = new object[]
        {
            new { id = 2, action = "Modification", field = DraftingSources.ParentField, oldValue = (string?)null, newValue = "INC-2026-0403", author = "u",
                authorDisplayName = "U", at = new DateTime(2026, 12, 7, 7, 31, 0, DateTimeKind.Utc) },
        };
        var review = """{ "revue": "### Symptômes et impact\n\nMessagerie coupée.\n\n### Chronologie\n\n- 07/12/2026 08:12 : création.\n- 07/12/2026 11:30 : rétablie.\n\n### Rétablissement\n\nRelais redémarré.\n\n### Pistes pour l'analyse\n\nPourquoi le relais ?", "references": ["INC-2026-0403"] }""";
        api.Replies.Enqueue(review);
        api.Replies.Enqueue(review);
        Request(902, "review", "problem", 402);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(902);
        Assert.NotNull(report);
        Assert.Equal(("En échec", 2), (report!.Value.GetProperty("status").GetString(), report.Value.GetProperty("discardedFacts").GetInt32()));
        Assert.Contains("11:30", report.Value.GetProperty("reason").GetString());
        Assert.DoesNotContain(api.Proposals, p => p.GetProperty("requestId").GetInt32() == 902);

        // Seul le majeur et son enfant partent, avec la chronologie à l'heure de Paris ; l'incident non majeur n'entre pas.
        var user = api.ModelRequests.Last().GetProperty("messages")[1].GetProperty("content").GetString()!;
        Assert.Contains("INC-2026-0403", user);
        Assert.Contains("07/12/2026 08:12", user);
        Assert.Contains("07/12/2026 08:31 — rattachement de INC-2026-0405 (Réseau)", user);
        Assert.Contains("Incidents enfants : 1 (Réseau)", user);
        Assert.DoesNotContain("INC-2026-0404", user);
    }

    [Fact]
    public async Task RED_08_un_compte_prenom_nom_de_l_annuaire_n_est_jamais_retabli_dans_l_article()
    {
        // #541 : « rivo.andria », ni auteur, ni demandeur, ni responsable, n'est pas pris pour un nom d'hôte : l'annuaire le connaît.
        api.DirectoryAccounts["rivo.andria"] = true;
        api.Records["incident/407"] = new
        {
            incident = Incident(407, resolution: "Compte de rivo.andria déverrouillé dans l'annuaire ; config.json relu."), childIds = Array.Empty<int>(),
            links = Array.Empty<object>(),
        };
        api.Replies.Enqueue("""{ "type": "Solution", "titre": "Compte verrouillé", "resume": "COMPTE_1 ne pouvait plus se connecter.", "contenu": "1. Déverrouiller le compte de COMPTE_1 dans l'annuaire.", "mots_cles": ["annuaire"], "references": ["INC-2026-0407"] }""");
        Request(904, "article", "incident", 407);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(904);
        Assert.NotNull(report);
        Assert.Equal("Terminée", report!.Value.GetProperty("status").GetString());
        Assert.Contains(api.AccountQueries, q => q.SequenceEqual(["rivo.andria", "config.json"]));
        var user = api.ModelRequests.Last().GetProperty("messages")[1].GetProperty("content").GetString()!;
        Assert.DoesNotContain("rivo.andria", user);
        Assert.Contains("Compte de COMPTE_1 déverrouillé", user);
        var proposal = Assert.Single(api.Proposals, p => p.GetProperty("requestId").GetInt32() == 904);
        var article = JsonDocument.Parse(proposal.GetProperty("after").GetString()!).RootElement;
        Assert.Equal("1. Déverrouiller le compte de l'utilisateur dans l'annuaire.", article.GetProperty("content").GetString());
        Assert.DoesNotContain("nom d'hôte", proposal.GetProperty("reasons").GetString());
    }

    [Fact]
    public async Task RED_08_annuaire_injoignable_l_article_ne_part_pas_au_modele()
    {
        api.Records["incident/408"] = new
        {
            incident = Incident(408, resolution: "Compte de annuaire.hs déverrouillé."), childIds = Array.Empty<int>(), links = Array.Empty<object>(),
        };
        var calls = api.ModelRequests.Count;
        Request(905, "article", "incident", 408);

        using var container = Container();
        container.CreateClient();
        var report = await FinalReport(905);
        Assert.NotNull(report);
        Assert.Equal("En échec", report!.Value.GetProperty("status").GetString());
        Assert.Contains("Annuaire injoignable", report.Value.GetProperty("reason").GetString());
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
        Assert.Equal("En échec", report!.Value.GetProperty("status").GetString());
        Assert.Contains("500", report.Value.GetProperty("reason").GetString());
    }
}
