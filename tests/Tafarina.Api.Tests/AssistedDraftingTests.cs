using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.IncidentManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// Rédaction assistée, étape 1 (API) : demandes (RED-02 à RED-04), lectures des sources avec les droits du demandeur
/// (RED-03, RED-05), brouillons déposés, relus et décidés par leur seul demandeur (RED-09), auteur et origine (RED-10),
/// réglages (RED-13), conservation (RED-14).
/// </summary>
[Collection("api-fonctionnalites")]
public class AssistedDraftingTests(ApiFixture api) : IAsyncLifetime
{
    private const string Requests = "/api/assisted-drafting/requests";

    public async Task InitializeAsync()
    {
        // Le démarrage de l'API applique les migrations : lancé seul, ce test arrive avant elles.
        await api.Client().GetAsync("/health/live");
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "Tafarina")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .UseSetting("Features:Token", FakeFeaturesContainer.Token).UseSetting("Features:InternalPort", "8081")
        // RED-08 : comptes de l'annuaire de test, sans LDAP.
        .ConfigureTestServices(s =>
        {
            s.RemoveAll<IAccountDirectory>();
            s.AddSingleton<IAccountDirectory, FakeAccountDirectory>();
        }));

    private static HttpClient As(WebApplicationFactory<Program> factory, string username, string role, params string[] groups)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token(username, role, groups));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Message(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"HTTP {(int)res.StatusCode} au lieu de {(int)expected} : {body}");
        return body.Length == 0 ? "" : JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;
    private static string Str(JsonElement e, string p) => e.GetProperty(p).GetString()!;

    /// <summary>Requête au conteneur sur le port interne : statut HTTP et corps.</summary>
    private static async Task<(int Status, JsonElement Body)> Internal(WebApplicationFactory<Program> host, string method, string path, object? body = null)
    {
        var context = await host.Server.SendAsync(c =>
        {
            c.Request.Method = method; c.Request.Path = path; c.Connection.LocalPort = 8081;
            c.Request.Headers.Authorization = $"Bearer {FakeFeaturesContainer.Token}";
            if (body is not null)
            {
                c.Request.ContentType = "application/json";
                c.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(body));
            }
        });
        var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context.Response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement);
    }

    /// <summary>Le conteneur dépose le brouillon d'une demande (OPT-14, RED-09).</summary>
    private static Task<(int Status, JsonElement Body)> Deposit(WebApplicationFactory<Program> host, int request, string targetType, int target,
        string field, string after, string reasons = "") =>
        Internal(host, "POST", "/internal/proposals", new
        {
            feature = FeatureCatalog.AssistedDrafting, targetType, targetId = target, field, after, reasons,
            cited = Array.Empty<object>(), confidence = (double?)null, requestId = request,
        });

    private static string Article(string title, string content = "1. Redémarrer le service d'impression.\n2. Vider la file.") =>
        JsonSerializer.Serialize(new { type = "Solution", title, summary = "Impression bloquée après la mise à jour.", content, keywords = new[] { "impression", "file" } });

    /// <summary>Un périmètre, son gestionnaire <c>gest.&lt;tag&gt;</c>, son agent <c>agent.&lt;tag&gt;</c> ; la rédaction assistée activée.</summary>
    private async Task<int> SiteAsync(string tag)
    {
        var perimeter = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = $"gest.{tag}", PrincipalDisplayName = "Gestionnaire", Role = "Manager",
        });
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = $"agent.{tag}", PrincipalDisplayName = "Agent", Role = "User",
        });
        if (!await db.OptionalFeatures.AnyAsync(f => f.Key == FeatureCatalog.AssistedDrafting))
            db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedDrafting, Enabled = true, UpdatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        return perimeter;
    }

    /// <summary>Un incident du périmètre, créé par <paramref name="by"/>, passé Résolu (ou laissé ouvert) en base.</summary>
    private async Task<JsonElement> IncidentAsync(HttpClient by, int perimeter, string title, string? resolution = "Service d'impression redémarré.",
        bool major = false, string status = "Résolu")
    {
        var incident = await Json(await by.PostAsJsonAsync("/api/incidents", new
        {
            title, description = "Plus aucune impression depuis 8 h.", impact = "Moyen", urgency = "Moyenne", category = "Test", affectedService = "Test",
            isMajor = major, perimeterId = perimeter,
        }));
        await using var db = api.Database();
        var row = await db.Incidents.SingleAsync(i => i.Id == Id(incident));
        (row.Status, row.Resolution, row.ResolutionCode, row.ResolvedAt) = (status, resolution, resolution is null ? null : "Correctif appliqué",
            status == "Résolu" ? DateTime.UtcNow : null);
        await db.SaveChangesAsync();
        return incident;
    }

    private static Task<HttpResponseMessage> Ask(HttpClient client, string task, string type, int id) =>
        client.PostAsJsonAsync(Requests, new { task, targetType = type, targetId = id });

    [Fact]
    public async Task OPT_04_coupee_les_routes_n_existent_pas_et_le_conteneur_est_refuse()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var incident = await IncidentAsync(api.Client(), perimeter, $"Impression {tag}");
        await using (var db = api.Database())
            await db.OptionalFeatures.Where(f => f.Key == FeatureCatalog.AssistedDrafting).ExecuteDeleteAsync();
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        Assert.Equal(HttpStatusCode.NotFound, (await Ask(agent, "article", "incident", Id(incident))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await agent.PostAsJsonAsync("/api/assisted-drafting/proposals/1/article", new { })).StatusCode);
        Assert.Equal(403, (await Internal(factory, "GET", "/internal/assisted-drafting/requests/1")).Status);
    }

    [Fact]
    public async Task RED_02_RED_04_demande_d_article_une_seule_ouverte_suivie_par_son_seul_demandeur_et_annoncee_au_fil()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        await SiteAsync($"{tag}b");   // l'agent d'un autre périmètre
        var admin = api.Client();
        var incident = await IncidentAsync(admin, perimeter, $"Impression {tag}");
        var open = await IncidentAsync(admin, perimeter, $"Impression lente {tag}", status: "En cours");
        var bare = await IncidentAsync(admin, perimeter, $"Impression muette {tag}", resolution: null);
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var colleague = As(factory, $"gest.{tag}", "User");
        var stranger = As(factory, $"agent.{tag}b", "User");

        // RED-01 : un incident Résolu ou Clos dont la résolution est renseignée ; RED-03 : qui le voit.
        Assert.Contains("résolu ou clos", await Message(await Ask(agent, "article", "incident", Id(open)), HttpStatusCode.BadRequest));
        Assert.Contains("résolution", await Message(await Ask(agent, "article", "incident", Id(bare)), HttpStatusCode.BadRequest));
        Assert.Equal(HttpStatusCode.NotFound, (await Ask(stranger, "article", "incident", Id(incident))).StatusCode);
        Assert.Contains("Tâche inconnue", await Message(await Ask(agent, "relance", "incident", Id(incident)), HttpStatusCode.BadRequest));
        Assert.Contains("vise", await Message(await Ask(agent, "article", "problem", Id(incident)), HttpStatusCode.BadRequest));

        var res = await Ask(agent, "article", "incident", Id(incident));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var request = await Json(res);
        Assert.Equal(("Demandée", "article", "incident", Id(incident)), (Str(request, "status"), Str(request, "task"), Str(request, "targetType"),
            request.GetProperty("targetId").GetInt32()));

        // RED-04 : une seule demande ouverte par tâche et par fiche, quel que soit le demandeur.
        Assert.Contains("déjà en préparation", await Message(await Ask(colleague, "article", "incident", Id(incident)), HttpStatusCode.Conflict));
        // La demande n'existe que pour son demandeur.
        Assert.Equal("Demandée", Str(await Json(await agent.GetAsync($"{Requests}/{Id(request)}")), "status"));
        Assert.Equal(HttpStatusCode.NotFound, (await colleague.GetAsync($"{Requests}/{Id(request)}")).StatusCode);
        Assert.Single((await Json(await agent.GetAsync($"{Requests}?targetType=incident&targetId={Id(incident)}"))).EnumerateArray());
        Assert.Empty((await Json(await colleague.GetAsync($"{Requests}?targetType=incident&targetId={Id(incident)}"))).EnumerateArray());

        // OPT-12 : le fil annonce la demande, dans le périmètre de la fiche.
        await using (var db = api.Database())
            Assert.True(await db.FeatureEvents.AnyAsync(e => e.Type == FeatureEventSources.DraftRequested && e.EntityId == Id(request)
                && e.EntityType == "drafting-request" && e.PerimeterId == perimeter));
    }

    [Fact]
    public async Task RED_04_RED_13_limite_par_heure_delai_depasse_et_tache_retiree_par_l_Admin()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var first = await IncidentAsync(admin, perimeter, $"Impression A {tag}");
        var second = await IncidentAsync(admin, perimeter, $"Impression B {tag}");
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");

        // RED-13 : bornes vérifiées, chaque réglage changé tracé.
        Assert.Contains("Délai", await Message(await admin.PutAsJsonAsync("/api/admin/features/assisted-drafting/settings",
            new { tasks = new[] { "article", "review" }, timeoutMinutes = 1 }), HttpStatusCode.BadRequest));
        var saved = await Json(await admin.PutAsJsonAsync("/api/admin/features/assisted-drafting/settings",
            new { tasks = new[] { "review", "article", "review" }, requestsPerHour = 1 }));
        Assert.Equal(["article", "review"], saved.GetProperty("tasks").EnumerateArray().Select(t => t.GetString()));
        await using (var db = api.Database())
            Assert.True(await db.AuditEntries.AnyAsync(a => a.Field == "Rédaction assistée — Demandes par utilisateur et par heure" && a.NewValue == "1"));

        // RED-04 : sans compte rendu dans le délai, la demande passe En échec, avec son motif.
        var request = await Json(await Ask(agent, "article", "incident", Id(first)));
        await using (var db = api.Database())
            await db.AssistedDraftingRequests.Where(r => r.Id == Id(request))
                .ExecuteUpdateAsync(u => u.SetProperty(r => r.UpdatedAt, DateTime.UtcNow.AddMinutes(-11)));
        var failed = await Json(await agent.GetAsync($"{Requests}/{Id(request)}"));
        Assert.Equal("En échec", Str(failed, "status"));
        Assert.Contains("10 minutes", Str(failed, "reason"));

        // RED-04 : 1 demande par heure (réglage) : la deuxième attend.
        Assert.Contains("par heure", await Message(await Ask(agent, "article", "incident", Id(second)), HttpStatusCode.TooManyRequests));

        // RED-13 : une tâche retirée ne se demande plus.
        await Json(await admin.PutAsJsonAsync("/api/admin/features/assisted-drafting/settings", new { tasks = new[] { "review" } }));
        Assert.Contains("non proposée", await Message(await Ask(As(factory, $"gest.{tag}", "User"), "article", "incident", Id(second)),
            HttpStatusCode.BadRequest));
        Assert.Equal(["review"], (await Json(await agent.GetAsync("/api/assisted-drafting/settings"))).GetProperty("tasks")
            .EnumerateArray().Select(t => t.GetString()));
        await using (var db = api.Database())
            await db.OptionalFeatures.Where(f => f.Key == FeatureCatalog.AssistedDrafting)
                .ExecuteUpdateAsync(u => u.SetProperty(f => f.SettingsJson, (string?)null));
    }

    [Fact]
    public async Task RED_03_RED_05_les_sources_se_lisent_avec_les_droits_du_demandeur_notes_de_travail_comprises()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var other = await SiteAsync($"{tag}b");
        var admin = api.Client();
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var manager = As(factory, $"gest.{tag}", "User");
        // L'agent a déclaré l'incident : côté demandeur, il ne lit pas les notes de travail (SOC-24).
        var incident = await IncidentAsync(agent, perimeter, $"Impression {tag}");
        await Json(await admin.PostAsJsonAsync("/api/comments", new { type = "incident", id = Id(incident), body = "Merci, ça remarche." }));
        await Json(await admin.PostAsJsonAsync("/api/comments", new { type = "incident", id = Id(incident), visibility = "Note", body = "Pilote réinstallé sur le serveur." }));

        var mine = await Json(await Ask(agent, "article", "incident", Id(incident)));
        var (status, comments) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}/records/incident/{Id(incident)}/comments");
        Assert.Equal(200, status);
        Assert.Equal(["Merci, ça remarche."], comments.GetProperty("comments").EnumerateArray().Select(c => Str(c, "body")));
        var (_, read) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}");
        Assert.Equal(("article", Id(incident), 20), (Str(read, "task"), read.GetProperty("targetId").GetInt32(),
            read.GetProperty("limits").GetProperty("comments").GetInt32()));
        Assert.False(string.IsNullOrEmpty(Str(read, "timeZone")));
        Assert.Equal($"Site {tag}", Str(read, "perimeterName"));   // RED-08 : nommé dans les avertissements
        // La chronologie : le journal d'audit de la fiche, du plus ancien au plus récent.
        var (_, history) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}/records/incident/{Id(incident)}/history");
        Assert.Equal("Création", Str(history.EnumerateArray().First(), "action"));

        // Échec rapporté : la demande est finie, ses sources ne se lisent plus.
        Assert.Contains("motif", Str((await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(mine)}", new { status = "En échec" })).Body, "message"));
        Assert.Equal(200, (await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(mine)}", new { status = "En cours" })).Status);
        Assert.Equal(200, (await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(mine)}",
            new { status = "En échec", reason = "Modèle injoignable.", discardedSchema = 1 })).Status);
        Assert.Equal(409, (await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(mine)}/records/incident/{Id(incident)}/comments")).Status);
        var shown = await Json(await agent.GetAsync($"{Requests}/{Id(mine)}"));
        Assert.Equal(("En échec", "Modèle injoignable."), (Str(shown, "status"), Str(shown, "reason")));

        // Le gestionnaire du périmètre traite l'incident : il lit aussi les notes de travail.
        var theirs = await Json(await Ask(manager, "article", "incident", Id(incident)));
        var (_, all) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(theirs)}/records/incident/{Id(incident)}/comments");
        Assert.Equal(2, all.GetProperty("comments").GetArrayLength());
        // Hors de ses périmètres, une fiche n'existe pas pour lui.
        var elsewhere = await IncidentAsync(admin, other, $"Ailleurs {tag}");
        Assert.Equal(404, (await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(theirs)}/records/incident/{Id(elsewhere)}")).Status);
    }

    [Fact]
    public async Task RED_03_revue_par_qui_peut_modifier_le_probleme_sans_l_enfant_d_un_autre_perimetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var siege = await SiteAsync(tag);
        var usine = await SiteAsync($"{tag}u");
        var admin = api.Client();
        var major = await IncidentAsync(admin, siege, $"Messagerie coupée {tag}", major: true);
        var child = await IncidentAsync(admin, usine, $"Messagerie coupée à l'usine {tag}");
        await using (var db = api.Database())
            await db.Incidents.Where(i => i.Id == Id(child)).ExecuteUpdateAsync(u => u.SetProperty(i => i.ParentId, Id(major)));
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Coupures de messagerie {tag}", description = "", impact = "Élevé", urgency = "Élevée", category = "Test", affectedService = "Test",
            perimeterId = siege,
        }));
        var lonely = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Lenteurs {tag}", description = "d", impact = "Faible", urgency = "Faible", category = "Test", affectedService = "Test", perimeterId = siege,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        var linked = await IncidentAsync(admin, usine, $"Relais de l'usine {tag}");
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(linked) }));
        using var factory = Factory();

        // RED-03 : la revue, pour qui peut modifier le problème (gestionnaire, PER-06).
        Assert.Equal(HttpStatusCode.Forbidden, (await Ask(As(factory, $"agent.{tag}", "User"), "review", "problem", Id(problem))).StatusCode);
        var manager = As(factory, $"gest.{tag}", "User");
        Assert.Contains("incident majeur", await Message(await Ask(manager, "review", "problem", Id(lonely)), HttpStatusCode.BadRequest));
        var request = await Json(await Ask(manager, "review", "problem", Id(problem)));

        // Le problème cite l'incident majeur ; l'incident majeur ne cite pas son enfant d'Usine, que le demandeur ne voit pas.
        var (_, read) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/problem/{Id(problem)}");
        Assert.Equal([Ref(major)], read.GetProperty("links").EnumerateArray().Select(l => Str(l, "reference")));
        var (_, inc) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(major)}");
        Assert.Empty(inc.GetProperty("childIds").EnumerateArray());
        Assert.True(inc.GetProperty("incident").GetProperty("isMajor").GetBoolean());
        Assert.Equal(404, (await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(child)}/history")).Status);
        // PER-08 : la chronologie du majeur ne nomme pas l'incident d'Usine qui lui est lié, comme l'onglet Historique.
        var (_, chronology) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(major)}/history");
        Assert.DoesNotContain(Ref(linked), chronology.GetRawText());
        Assert.Contains(chronology.EnumerateArray(), h => h.GetProperty("newValue").GetString() == "Enregistrement d'un autre périmètre");

        // L'Admin voit tous les périmètres : sa demande lit l'enfant (une seule demande ouverte : celle du gestionnaire close d'abord).
        await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(request)}", new { status = "En échec", reason = "Essai." });
        // Client de cette fabrique : celui du banc partagé garde 30 s l'état « coupée » d'un test précédent (OPT-04).
        var all = await Json(await Ask(As(factory, "hery.rakoto", "Admin"), "review", "problem", Id(problem)));
        var (_, wide) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(all)}/records/incident/{Id(major)}");
        Assert.Equal([Id(child)], wide.GetProperty("childIds").EnumerateArray().Select(c => c.GetInt32()));
    }

    [Fact]
    public async Task RED_05_INC_16_le_rattachement_trace_au_journal_de_l_enfant_date_la_chronologie_de_la_revue()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var siege = await SiteAsync(tag);
        var admin = api.Client();
        // #940 : un parent résolu ne reçoit plus d'enfant ; le majeur est résolu après les rattachements.
        var major = await IncidentAsync(admin, siege, $"Messagerie coupée {tag}", resolution: null, major: true, status: "En cours");
        var relay = await IncidentAsync(admin, siege, $"Relais en panne {tag}", resolution: null, status: "En cours");
        var child = await IncidentAsync(admin, siege, $"Plus de courriel {tag}", resolution: null, status: "En cours");
        async Task Parent(string? reference) =>
            await Json(await admin.PutAsJsonAsync($"/api/incidents/{Id(child)}/parent", new { parentReference = reference }));
        static string? Opt(JsonElement e, string p) => e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        // INC-16 par sa route : rattaché, rattaché de nouveau au même parent (rien ne change), à un autre, détaché, rattaché au majeur.
        await Parent(Ref(major));
        await Parent(Ref(major));
        await Parent(Ref(relay));
        await Parent(null);
        await Parent(Ref(major));
        var lines = (await Json(await admin.GetAsync($"/api/audit?type=incident&id={Id(child)}"))).EnumerateArray()
            .Where(l => Opt(l, "field") == Incident.ParentField).Reverse().ToList();
        Assert.Equal([(null, Ref(major)), (Ref(major), Ref(relay)), (Ref(relay), null), (null, Ref(major))],
            lines.Select(l => (Opt(l, "oldValue"), Opt(l, "newValue"))));
        Assert.All(lines, l => Assert.Equal(("Modification", "Saisie"), (Str(l, "action"), Str(l, "origin"))));
        await using (var db = api.Database())
        {
            var row = await db.Incidents.SingleAsync(i => i.Id == Id(major));
            (row.Status, row.Resolution, row.ResolutionCode, row.ResolvedAt) = ("Résolu", "Relais remplacé.", "Correctif appliqué", DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        // RED-05 : la revue d'un problème relié au majeur lit l'enfant et, dans son historique, la ligne qui le rattache.
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Coupures de messagerie {tag}", description = "", impact = "Élevé", urgency = "Élevée", category = "Test", affectedService = "Test",
            perimeterId = siege,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        using var factory = Factory();
        var request = await Json(await Ask(As(factory, $"gest.{tag}", "User"), "review", "problem", Id(problem)));
        var (_, inc) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(major)}");
        Assert.Equal([Id(child)], inc.GetProperty("childIds").EnumerateArray().Select(c => c.GetInt32()));
        var (status, history) = await Internal(factory, "GET", $"/internal/assisted-drafting/requests/{Id(request)}/records/incident/{Id(child)}/history");
        Assert.Equal(200, status);
        Assert.Equal(Ref(major), Opt(history.EnumerateArray().Last(h => Opt(h, "field") == Incident.ParentField), "newValue"));
    }

    [Fact]
    public async Task RED_08_les_noms_prenom_nom_des_sources_verifies_dans_l_annuaire()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var incident = await IncidentAsync(api.Client(), perimeter, $"Compte verrouillé {tag}");
        using var factory = Factory();
        var request = await Json(await Ask(As(factory, $"gest.{tag}", "User"), "article", "incident", Id(incident)));
        var path = $"/internal/assisted-drafting/requests/{Id(request)}/accounts";

        // Seuls les comptes de l'annuaire reviennent, dans la graphie reçue ; une autre forme est ignorée, un doublon aussi.
        var (status, found) = await Internal(factory, "POST", path, new { names = new[] { "Lova.Rabe", "srv01.lan", "a b", "lova.rabe", "x@y.fr", "config.json" } });
        Assert.Equal(200, status);
        Assert.Equal(["Lova.Rabe"], found.GetProperty("accounts").EnumerateArray().Select(a => a.GetString()));
        Assert.Empty((await Internal(factory, "POST", path, new { names = Array.Empty<string>() })).Body.GetProperty("accounts").EnumerateArray());
        // 50 noms au plus ; annuaire injoignable : 503, que le conteneur sait lire.
        Assert.Equal(400, (await Internal(factory, "POST", path, new { names = Enumerable.Range(0, 51).Select(i => $"nom.n{i}") })).Status);
        Assert.Equal(503, (await Internal(factory, "POST", path, new { names = new[] { "annuaire.hs" } })).Status);
        // Une demande finie ne se lit plus, ni ses comptes ; une demande inconnue n'existe pas.
        await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(request)}", new { status = "En échec", reason = "Essai." });
        Assert.Equal(409, (await Internal(factory, "POST", path, new { names = new[] { "lova.rabe" } })).Status);
        Assert.Equal(404, (await Internal(factory, "POST", "/internal/assisted-drafting/requests/999999/accounts", new { names = new[] { "lova.rabe" } })).Status);
    }

    [Fact]
    public async Task RED_09_RED_10_brouillon_d_article_vu_et_accepte_par_son_seul_demandeur_article_cree_relie_et_trace()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var incident = await IncidentAsync(admin, perimeter, $"Impression {tag}");
        using var factory = Factory();
        var manager = As(factory, $"gest.{tag}", "User");
        var agent = As(factory, $"agent.{tag}", "User");
        var request = await Json(await Ask(manager, "article", "incident", Id(incident)));

        // Le dépôt répond à sa demande : même tâche, même fiche, JSON conforme (RED-06).
        Assert.Equal(400, (await Deposit(factory, Id(request), "incident", Id(incident), "article", "{\"type\":\"Note\"}")).Status);
        Assert.Equal(400, (await Internal(factory, "POST", "/internal/proposals", new
        {
            feature = FeatureCatalog.AssistedDrafting, targetType = "incident", targetId = Id(incident), field = "article", after = Article("x"),
        })).Status);
        var (status, created) = await Deposit(factory, Id(request), "incident", Id(incident), "article", Article($"Impression bloquée {tag}"),
            "Ce brouillon s'appuie sur des notes de travail ; publié, l'article sera lu par toute l'organisation.");
        Assert.Equal(201, status);
        var proposal = Id(created);
        var done = await Json(await manager.GetAsync($"{Requests}/{Id(request)}"));
        Assert.Equal(("Terminée", proposal), (Str(done, "status"), done.GetProperty("proposalId").GetInt32()));
        // Demande terminée : un second dépôt est refusé.
        Assert.Equal(409, (await Deposit(factory, Id(request), "incident", Id(incident), "article", Article("Autre"))).Status);

        // RED-09 : seul le demandeur voit son brouillon, et le décide.
        var drafts = await Json(await manager.GetAsync($"/api/incidents/{Id(incident)}/proposals"));
        var draft = Assert.Single(drafts.EnumerateArray());
        Assert.Equal(("article", false, false), (Str(draft, "field"), draft.GetProperty("stale").GetBoolean(), draft.GetProperty("changed").GetBoolean()));
        Assert.Empty((await Json(await agent.GetAsync($"/api/incidents/{Id(incident)}/proposals"))).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await agent.PostAsync($"/api/incidents/{Id(incident)}/proposals/{proposal}/reject", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await agent.PostAsJsonAsync($"/api/assisted-drafting/proposals/{proposal}/article",
            JsonDocument.Parse(Article("x")).RootElement)).StatusCode);
        // Un brouillon d'article ne s'accepte pas par la modification de l'incident.
        var put = new HttpRequestMessage(HttpMethod.Put, $"/api/incidents/{Id(incident)}")
        {
            Content = JsonContent.Create(new { title = $"Impression {tag}", impact = "Moyen", urgency = "Moyenne", isMajor = false }),
        };
        put.Headers.Add("X-Tafarina-Proposal", proposal.ToString());
        Assert.Contains("route propre", await Message(await manager.SendAsync(put), HttpStatusCode.BadRequest));

        // RED-09 : la fiche change (clôture) ; le brouillon n'est pas recalculé, il le dit, et reste acceptable.
        await using (var db = api.Database())
            await db.Incidents.Where(i => i.Id == Id(incident)).ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, "Clos")
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow.AddMinutes(1)));
        Assert.True((await Json(await manager.GetAsync($"/api/incidents/{Id(incident)}/proposals"))).EnumerateArray().Single().GetProperty("changed").GetBoolean());

        var res = await manager.PostAsJsonAsync($"/api/assisted-drafting/proposals/{proposal}/article", JsonDocument.Parse(Article($"Impression bloquée {tag}")).RootElement);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var article = await Json(res);
        Assert.Equal(("Brouillon", $"gest.{tag}", perimeter), (Str(article, "status"), Str(article, "createdBy"), article.GetProperty("perimeterId").GetInt32()));
        await using (var db = api.Database())
        {
            var p = await db.Proposals.AsNoTracking().SingleAsync(x => x.Id == proposal);
            Assert.Equal(("Acceptée", $"gest.{tag}"), (p.Status, p.RequestedBy));
            Assert.True(await db.ItemLinks.AnyAsync(l => l.FromType == "incident" && l.FromId == Id(incident) && l.ToType == "article" && l.ToId == Id(article)));
        }
        // RED-10 : le journal de l'article porte l'origine « Rédaction assistée ».
        var audit = (await Json(await admin.GetAsync($"/api/audit?type=article&id={Id(article)}"))).EnumerateArray().ToList();
        Assert.Contains(audit, a => Str(a, "action") == "Création" && Str(a, "origin") == "Rédaction assistée");
        // RED-10, KB-16 : seul rédacteur, le gestionnaire ne publie pas l'article qu'il a accepté.
        var publish = await manager.PutAsJsonAsync($"/api/knowledge/{Id(article)}", new
        {
            title = Str(article, "title"), description = Str(article, "description"), status = "Publié", articleType = "Solution",
            content = Str(article, "content"), keywords = "impression, file",
        });
        Assert.Contains("Quatre yeux", await Message(publish, HttpStatusCode.BadRequest));
        // Décidé : il n'est plus proposé.
        Assert.Empty((await Json(await manager.GetAsync($"/api/incidents/{Id(incident)}/proposals"))).EnumerateArray());
    }

    [Fact]
    public async Task RED_09_brouillon_d_article_modifie_a_la_relecture_compte_corrige()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var incident = await IncidentAsync(api.Client(), perimeter, $"Impression {tag}");
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var request = await Json(await Ask(agent, "article", "incident", Id(incident)));
        var (_, created) = await Deposit(factory, Id(request), "incident", Id(incident), "article", Article($"Impression bloquée {tag}"));
        var edited = JsonDocument.Parse(Article($"Impression bloquée {tag}", "1. Redémarrer le spouleur.")).RootElement;
        Assert.Equal(HttpStatusCode.Created, (await agent.PostAsJsonAsync($"/api/assisted-drafting/proposals/{Id(created)}/article", edited)).StatusCode);
        await using var db = api.Database();
        var p = await db.Proposals.AsNoTracking().SingleAsync(x => x.Id == Id(created));
        Assert.Equal("Corrigée", p.Status);
        Assert.Contains("spouleur", p.FinalValue);
    }

    [Fact]
    public async Task RED_09_revue_acceptee_par_la_modification_du_probleme_sous_son_intertitre_ou_ecartee()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var major = await IncidentAsync(admin, perimeter, $"Messagerie coupée {tag}", major: true);
        object Problem(string description) => new
        {
            title = $"Coupures de messagerie {tag}", description, impact = "Élevé", urgency = "Élevée", category = "Test", affectedService = "Test",
            perimeterId = perimeter,
        };
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", Problem("Constat initial.")));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        using var factory = Factory();
        var manager = As(factory, $"gest.{tag}", "User");
        const string review = "### Symptômes et impact\n\nMessagerie indisponible.\n\n### Chronologie\n\n- 07/12/2026 08:12 : création.";

        var first = await Json(await Ask(manager, "review", "problem", Id(problem)));
        var (_, created) = await Deposit(factory, Id(first), "problem", Id(problem), "description", review);
        var draft = Assert.Single((await Json(await manager.GetAsync($"/api/problems/{Id(problem)}/proposals"))).EnumerateArray());
        Assert.Equal(("description", "Constat initial."), (Str(draft, "field"), Str(draft, "before")));

        // « Remplir la description » : la description existante, puis la revue sous son intertitre.
        var put = new HttpRequestMessage(HttpMethod.Put, $"/api/problems/{Id(problem)}")
        {
            Content = JsonContent.Create(Problem(ReviewDraft.Combine("Constat initial.", review))),
        };
        put.Headers.Add("X-Tafarina-Proposal", Id(created).ToString());
        var updated = await Json(await manager.SendAsync(put));
        Assert.Contains("## Revue de l'incident majeur", Str(updated, "description"));
        await using (var db = api.Database())
        {
            Assert.Equal("Acceptée", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(created))).Status);
            Assert.True(await db.AuditEntries.AnyAsync(a => a.EntityType == "problem" && a.EntityId == Id(problem) && a.Field == "description"
                && a.Origin == "Rédaction assistée" && a.Author == $"gest.{tag}"));
        }

        // « Refaire » : la revue est écartée, puis redemandée.
        var second = await Json(await Ask(manager, "review", "problem", Id(problem)));
        var (_, again) = await Deposit(factory, Id(second), "problem", Id(problem), "description", review);
        Assert.Equal(HttpStatusCode.NoContent, (await manager.PostAsync($"/api/problems/{Id(problem)}/proposals/{Id(again)}/reject", null)).StatusCode);
        await using (var db = api.Database())
            Assert.Equal("Rejetée", (await db.Proposals.AsNoTracking().SingleAsync(p => p.Id == Id(again))).Status);
        Assert.Equal(HttpStatusCode.Accepted, (await Ask(manager, "review", "problem", Id(problem))).StatusCode);
    }

    [Fact]
    public async Task RED_14_une_demande_est_gardee_90_jours_et_part_avec_sa_fiche()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var old = await IncidentAsync(admin, perimeter, $"Ancienne {tag}");
        var gone = await IncidentAsync(admin, perimeter, $"Supprimée {tag}");
        using var factory = Factory();
        var agent = As(factory, $"agent.{tag}", "User");
        var aged = await Json(await Ask(agent, "article", "incident", Id(old)));
        await Json(await Ask(agent, "article", "incident", Id(gone)));
        await using var db = api.Database();
        await db.AssistedDraftingRequests.Where(r => r.Id == Id(aged)).ExecuteUpdateAsync(u => u.SetProperty(r => r.RequestedAt, DateTime.UtcNow.AddDays(-91)));
        Assert.True(await FeatureEventsRetention.PurgeDraftingRequestsAsync(db, DateTime.UtcNow) >= 1);
        Assert.False(await db.AssistedDraftingRequests.AnyAsync(r => r.Id == Id(aged)));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/incidents/{Id(gone)}")).StatusCode);
        Assert.False(await db.AssistedDraftingRequests.AnyAsync(r => r.TargetType == "incident" && r.TargetId == Id(gone)));
    }

    [Fact]
    public async Task RED_11_mesure_par_tache_part_modifiee_ecartes_duree_articles_publies_et_reporting_des_gestionnaires()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var perimeter = await SiteAsync(tag);
        var admin = api.Client();
        var incident = await IncidentAsync(admin, perimeter, $"Impression {tag}");
        var major = await IncidentAsync(admin, perimeter, $"Messagerie {tag}", major: true);
        var problem = await Json(await admin.PostAsJsonAsync("/api/problems", new
        {
            title = $"Coupures {tag}", description = "", impact = "Élevé", urgency = "Élevée", category = "Test", affectedService = "Test", perimeterId = perimeter,
        }));
        await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(major), toReference = Ref(problem) }));
        using var factory = Factory();
        var manager = As(factory, $"gest.{tag}", "User");
        var root = As(factory, "hery.rakoto", "Admin");

        // Un article : un brouillon écarté pour un fait absent, puis déposé, accepté avec un titre et un contenu retouchés.
        var article = await Json(await Ask(manager, "article", "incident", Id(incident)));
        var (_, draft) = await Deposit(factory, Id(article), "incident", Id(incident), "article", Article($"Impression bloquée {tag}"));
        Assert.Equal(200, (await Internal(factory, "POST", $"/internal/assisted-drafting/requests/{Id(article)}",
            new { status = "Terminée", discardedSchema = 0, discardedFacts = 1 })).Status);
        var created = await Json(await manager.PostAsJsonAsync($"/api/assisted-drafting/proposals/{Id(draft)}/article",
            JsonDocument.Parse(Article($"Imprimante bloquée {tag}", "1. Redémarrer le spouleur d'impression.")).RootElement));
        // Publié par l'Admin (quatre yeux, KB-16) : publié dans les 30 jours.
        Assert.True((await root.PutAsJsonAsync($"/api/knowledge/{Id(created)}", new
        {
            title = Str(created, "title"), description = Str(created, "description"), status = "Publié", articleType = "Solution",
            content = Str(created, "content"), keywords = "impression, file",
        })).IsSuccessStatusCode);
        // Une revue : écartée.
        var review = await Json(await Ask(manager, "review", "problem", Id(problem)));
        var (_, reviewDraft) = await Deposit(factory, Id(review), "problem", Id(problem), "description", "### Symptômes et impact\n\nCoupure.");
        Assert.Equal(HttpStatusCode.NoContent, (await manager.PostAsync($"/api/problems/{Id(problem)}/proposals/{Id(reviewDraft)}/reject", null)).StatusCode);

        var metrics = await Json(await root.GetAsync("/api/admin/assisted-drafting/metrics"));
        var month = metrics.GetProperty("windows").EnumerateArray().Single(w => w.GetProperty("days").GetInt32() == 30).GetProperty("tasks");
        var a = month.EnumerateArray().Single(t => Str(t, "task") == "article");
        Assert.True(a.GetProperty("decided").GetInt32() >= 1);
        Assert.True(a.GetProperty("corrected").GetInt32() >= 1);
        Assert.InRange(a.GetProperty("modifiedShare").GetInt32(), 1, 99);
        Assert.True(a.GetProperty("published").GetInt32() >= 1);
        Assert.True(a.GetProperty("discardedFacts").GetInt32() >= 1);
        Assert.True(a.GetProperty("done").GetInt32() >= 1);
        var r = month.EnumerateArray().Single(t => Str(t, "task") == "review");
        Assert.True(r.GetProperty("rejected").GetInt32() >= 1);
        Assert.Equal(JsonValueKind.Null, r.GetProperty("published").ValueKind);
        // La mesure est à l'Admin ; les gestionnaires lisent les décisions dans le reporting, pour leurs périmètres (REP-70).
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/admin/assisted-drafting/metrics")).StatusCode);
        var report = await Json(await manager.GetAsync($"/api/reports/dashboard/assisted?perimeter={perimeter}"));
        var tasks = report.GetProperty("drafting").GetProperty("tasks").EnumerateArray().ToList();
        Assert.Equal((1, 1), (tasks.Single(t => Str(t, "task") == "article").GetProperty("corrected").GetInt32(),
            tasks.Single(t => Str(t, "task") == "review").GetProperty("rejected").GetInt32()));
        // La durée habituelle d'une demande, pour l'écran « En préparation… ».
        var settings = await Json(await manager.GetAsync("/api/assisted-drafting/settings"));
        Assert.Equal(JsonValueKind.Number, settings.GetProperty("usualSeconds").GetProperty("article").ValueKind);
    }
}
