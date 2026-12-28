using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Tests;

/// <summary>
/// Cartographie de la CMDB et résilience, étape 1 (F19) : tiers (CAR-01), type Données et ses relations (CAR-02, CAR-03),
/// cibles de continuité d'un service (CAR-04), cartes d'un service, d'un CI et de la CMDB (CAR-05 à CAR-08), dégradation de
/// proche en proche (CAR-09), fiche de reconstruction et tests de restauration (CAR-15, CAR-17).
/// </summary>
[Collection("api-cmdb")]
public class CartographyTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static object Ci(string title, string type, string tag, string status = "En service") => new
    {
        title = $"{title}-{tag}", ciType = type, environment = "Production", status,
        ownerType = "User", ownerId = $"owner.{tag}", ownerDisplayName = "Propriétaire",
        // Une application en service porte sa gouvernance (CFG-43) ; un équipement physique son identification (CFG-44).
        appCode = type == "Application" ? $"APP-{tag}-{title}".ToUpperInvariant() : null,
        businessUnit = type == "Application" ? "Sinistres" : null,
        businessOwnerType = type == "Application" ? "User" : null, businessOwnerId = type == "Application" ? $"metier.{tag}" : null,
        technicalOwnerType = type == "Application" ? "User" : null, technicalOwnerId = type == "Application" ? $"dsi.{tag}" : null,
        criticality = type == "Application" ? "Vitale" : null,
        vendor = type is "Réseau" or "Stockage" ? "Dell" : null,
        serialNumber = type is "Réseau" or "Stockage" ? $"SN-{tag}-{title}" : null,
        location = type is "Réseau" or "Stockage" ? "Salle 1" : null,
        rtoHours = type is "Application" or "Données" ? 8 : (int?)null,
        rpoHours = type is "Application" or "Données" ? 2 : (int?)null,
    };

    private async Task<JsonElement> Create(HttpClient c, string title, string type, string tag, string status = "En service") =>
        await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci(title, type, tag, status)));

    private static async Task Relate(HttpClient c, JsonElement source, string type, JsonElement target) =>
        await Json(await c.PostAsJsonAsync($"/api/configuration-items/{Id(source)}/relations", new { type, targetReference = Ref(target) }));

    private async Task<JsonElement> Service(HttpClient m, string tag, int? rto = null, int? rpo = null) =>
        await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = $"Gestion des sinistres {tag}", status = "En service", criticality = "Élevée", serviceHours = "24/7",
            ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = rto, rpoHours = rpo,
        }));

    /// <summary>Service ← portail (Supporte) ; portail Lit données ; VM Héberge portail ; hôte physique Héberge VM ; données Dépend de moteur.</summary>
    private async Task<(HttpClient M, JsonElement Svc, JsonElement App, JsonElement Data, JsonElement Engine, JsonElement Vm, JsonElement Host)> Setup(string tag)
    {
        var m = api.Client("Manager", $"chef.{tag}");
        var app = await Create(m, "portail", "Application", tag);
        var data = await Create(m, "base-sinistre", "Données", tag);
        var engine = await Create(m, "pg", "Base de données", tag);
        var vm = await Create(m, "vm", "Serveur", tag);
        var host = await Create(m, "hote", "Stockage", tag);
        await Relate(m, app, "Lit", data);
        await Relate(m, data, "Dépend de", engine);
        await Relate(m, vm, "Héberge", app);
        await Relate(m, host, "Héberge", vm);
        var svc = await Service(m, tag, 4, 1);
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(svc) }));
        return (m, svc, app, data, engine, vm, host);
    }

    private static Dictionary<string, JsonElement> Nodes(JsonElement map) =>
        map.GetProperty("nodes").EnumerateArray().Where(n => !n.GetProperty("hidden").GetBoolean())
            .ToDictionary(n => n.GetProperty("reference").GetString()!);

    [Fact]
    public async Task CAR_02_CAR_03_donnees_et_leurs_relations()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var data = await Create(m, "base-client", "Données", tag);
        Assert.Equal((8, 2), (data.GetProperty("rtoHours").GetInt32(), data.GetProperty("rpoHours").GetInt32()));   // RTO et RPO gardés
        var app = await Create(m, "crm", "Application", tag);
        var other = await Create(m, "erp", "Application", tag);
        var srv = await Create(m, "srv", "Serveur", tag);

        // Une relation de données va d'une application vers des données.
        var wrong = await m.PostAsJsonAsync($"/api/configuration-items/{Id(srv)}/relations", new { type = "Lit", targetReference = Ref(data) });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync($"/api/configuration-items/{Id(app)}/relations", new { type = "Écrit", targetReference = Ref(srv) })).StatusCode);
        // Une seule application propriétaire.
        await Relate(m, app, "Possède", data);
        var second = await m.PostAsJsonAsync($"/api/configuration-items/{Id(other)}/relations", new { type = "Possède", targetReference = Ref(data) });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        await Relate(m, other, "Lit", data);

        // CAR-03 : la perte des données touche les applications qui les possèdent ou les lisent.
        var impact = await Json(await m.GetAsync($"/api/configuration-items/{Id(data)}/impact"));
        var downstream = impact.GetProperty("downstream").EnumerateArray().Select(Ref).OrderBy(x => x).ToList();
        Assert.Equal(new[] { Ref(app), Ref(other) }.OrderBy(x => x), downstream);
    }

    [Fact]
    public async Task CAR_04_RTO_et_RPO_cibles_du_service()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var svc = await Service(m, tag, 4, 1);
        Assert.Equal((4, 1), (svc.GetProperty("rtoHours").GetInt32(), svc.GetProperty("rpoHours").GetInt32()));
        var bad = await m.PostAsJsonAsync("/api/services", new
        {
            title = $"Négatif {tag}", status = "En conception", criticality = "Faible", rtoHours = -1,
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task CAR_01_CAR_05_carte_d_un_service_en_trois_tiers()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, engine, vm, host) = await Setup(tag);
        var retired = await Create(m, "ancien", "Serveur", tag);
        await Relate(m, retired, "Héberge", app);
        await Json(await m.PutAsJsonAsync($"/api/configuration-items/{Id(retired)}", Ci("ancien", "Serveur", tag, "Retiré")));

        var map = await Json(await m.GetAsync($"/api/services/{Id(svc)}/map"));
        var nodes = Nodes(map);
        Assert.Equal(2, nodes[Ref(svc)].GetProperty("tier").GetInt32());
        Assert.Equal((1, 1), (nodes[Ref(app)].GetProperty("tier").GetInt32(), nodes[Ref(data)].GetProperty("tier").GetInt32()));
        Assert.Equal(new[] { 0, 0, 0 }, new[] { engine, vm, host }.Select(x => nodes[Ref(x)].GetProperty("tier").GetInt32()));
        Assert.False(nodes.ContainsKey(Ref(retired)));   // CI retiré exclu
        Assert.Equal((1, 2, 3), (nodes[Ref(app)].GetProperty("distance").GetInt32(), nodes[Ref(vm)].GetProperty("distance").GetInt32(),
            nodes[Ref(host)].GetProperty("distance").GetInt32()));
        var edges = map.GetProperty("edges").EnumerateArray()
            .Select(e => (e.GetProperty("source").GetString(), e.GetProperty("relation").GetString(), e.GetProperty("target").GetString())).ToList();
        Assert.Contains(($"ci:{Id(app)}", "Supporte", $"service:{Id(svc)}"), edges);
        Assert.Contains(($"ci:{Id(app)}", "Lit", $"ci:{Id(data)}"), edges);
        Assert.Contains(($"ci:{Id(host)}", "Héberge", $"ci:{Id(vm)}"), edges);
        Assert.False(map.GetProperty("truncated").GetBoolean());
    }

    [Fact]
    public async Task CAR_06_CAR_07_carte_d_un_CI_et_de_la_CMDB()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, engine, vm, host) = await Setup(tag);
        // Carte de la VM, profondeur 1 : l'hôte (amont), le portail (aval) et le service touché.
        var map = Nodes(await Json(await m.GetAsync($"/api/configuration-items/{Id(vm)}/map?depth=1")));
        Assert.Equal(new[] { Ref(app), Ref(host), Ref(svc), Ref(vm) }.OrderBy(x => x), map.Keys.OrderBy(x => x));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.GetAsync($"/api/configuration-items/{Id(vm)}/map?depth=6")).StatusCode);

        // Carte de la CMDB, filtrée par service puis par tier.
        var bySvc = Nodes(await Json(await m.GetAsync($"/api/configuration-items/map?service={Id(svc)}")));
        Assert.Equal(new[] { app, data, engine, vm, host, svc }.Select(Ref).OrderBy(x => x), bySvc.Keys.OrderBy(x => x));
        var tier1 = Nodes(await Json(await m.GetAsync($"/api/configuration-items/map?service={Id(svc)}&tier=1")));
        Assert.Equal(new[] { Ref(app), Ref(data) }.OrderBy(x => x), tier1.Keys.OrderBy(x => x));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.GetAsync("/api/configuration-items/map?tier=3")).StatusCode);
    }

    [Fact]
    public async Task CAR_08_CAR_09_perimetres_et_degradation_de_proche_en_proche()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, engine, vm, host) = await Setup(tag);
        // Avant : rien n'est hors service.
        Assert.False((await Json(await m.GetAsync($"/api/services/{Id(svc)}/degradation"))).GetProperty("degraded").GetBoolean());

        // Le moteur, deux niveaux sous le service, passe hors service : le service est dégradé, avec le chemin.
        await Json(await m.PutAsJsonAsync($"/api/configuration-items/{Id(engine)}", Ci("pg", "Base de données", tag, "Hors service")));
        var degradation = await Json(await m.GetAsync($"/api/services/{Id(svc)}/degradation"));
        Assert.True(degradation.GetProperty("degraded").GetBoolean());
        var cause = degradation.GetProperty("cis").EnumerateArray().Single();
        Assert.Equal(Ref(engine), Ref(cause));
        Assert.Equal(new[] { Ref(app), Ref(data), Ref(engine) }, cause.GetProperty("path").EnumerateArray().Select(Ref));

        // La VM passe dans un périmètre que le gestionnaire ne voit pas : elle figure sans être décrite, l'hôte reste sous elle.
        var elsewhere = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Usine {tag}" })));
        await using (var db = api.Database())
        {
            (await db.ConfigurationItems.SingleAsync(c => c.Id == Id(vm))).PerimeterId = elsewhere;
            await db.SaveChangesAsync();
        }
        var map = await Json(await m.GetAsync($"/api/services/{Id(svc)}/map"));
        var hidden = map.GetProperty("nodes").EnumerateArray().Single(n => n.GetProperty("hidden").GetBoolean());
        Assert.Equal((0, "CI d'un autre périmètre", 0), (hidden.GetProperty("id").GetInt32(), hidden.GetProperty("title").GetString(), hidden.GetProperty("tier").GetInt32()));
        Assert.DoesNotContain(map.GetProperty("nodes").EnumerateArray(), n => n.GetProperty("reference").GetString() == Ref(vm));
        Assert.True(Nodes(map).ContainsKey(Ref(host)));
        var key = hidden.GetProperty("key").GetString();
        Assert.Contains(map.GetProperty("edges").EnumerateArray(), e => e.GetProperty("source").GetString() == $"ci:{Id(host)}" && e.GetProperty("target").GetString() == key);
        // L'Admin voit la VM.
        Assert.True(Nodes(await Json(await api.Client().GetAsync($"/api/services/{Id(svc)}/map"))).ContainsKey(Ref(vm)));
    }

    [Fact]
    public async Task CAR_15_CAR_17_fiche_de_reconstruction_et_tests_de_restauration()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var vm = await Create(m, "vm", "Serveur", tag);
        var url = $"/api/configuration-items/{Id(vm)}/reconstruction";
        var empty = await Json(await m.GetAsync(url));
        Assert.False(empty.GetProperty("complete").GetBoolean());
        Assert.Equal(3, empty.GetProperty("missing").GetArrayLength());

        var article = await Json(await m.PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Reconstruire la VM {tag}", description = "Procédure", articleType = "Solution", content = "1. Restaurer", keywords = "pra",
        }));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, new { rebuildHours = 2.5, automation = "Totale" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, new { rebuildHours = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, new { procedureArticleId = 999999 })).StatusCode);
        var sheet = await Json(await m.PutAsJsonAsync(url, new
        {
            rebuildHours = 2.46, recoverySite = "Site de secours B", procedureArticleId = Id(article),
            automation = "Partielle", automationTool = "Terraform", confidence = "Moyen",
        }));
        Assert.Equal(2.5m, sheet.GetProperty("rebuildHours").GetDecimal());
        Assert.Equal(Ref(article), sheet.GetProperty("procedure").GetProperty("reference").GetString());
        Assert.Equal(new[] { "test de restauration réussi depuis moins de 12 mois" }, sheet.GetProperty("missing").EnumerateArray().Select(x => x.GetString()));

        // CAR-17 : le propriétaire ou un gestionnaire enregistre un test ; un autre utilisateur, non.
        var tests = $"/api/configuration-items/{Id(vm)}/restoration-tests";
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"autre.{tag}").PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date, result = "Réussi" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddDays(3), result = "Réussi" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date, result = "Bof" })).StatusCode);
        // Un test réussi d'il y a 13 mois ne suffit pas ; celui de la semaine dernière, si.
        var old = await Json(await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddMonths(-13), result = "Réussi" }));
        Assert.False(old.GetProperty("complete").GetBoolean());
        var owner = api.Client("User", $"owner.{tag}");
        var done = await Json(await owner.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddDays(-7), result = "Réussi", comment = "Restauration en 2 h" }));
        Assert.True(done.GetProperty("complete").GetBoolean());
        Assert.Equal(2, done.GetProperty("tests").GetArrayLength());
        await using (var db = api.Database())
            Assert.Equal(2, await db.RestorationTests.CountAsync(t => t.ConfigurationItemId == Id(vm)));

        // La procédure passe dans un périmètre que le gestionnaire ne voit pas, en brouillon : la fiche ne la décrit plus,
        // mais l'enregistrer de nouveau la garde ; en désigner une autre invisible est refusé.
        var elsewhere = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Siège {tag}" })));
        var hiddenArticle = Id(await Json(await api.Client().PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Autre procédure {tag}", description = "Procédure", articleType = "Solution", content = "1. Restaurer", keywords = "pra",
        })));
        await using (var db = api.Database())
        {
            (await db.KnowledgeArticles.SingleAsync(a => a.Id == Id(article))).PerimeterId = elsewhere;
            (await db.KnowledgeArticles.SingleAsync(a => a.Id == hiddenArticle)).PerimeterId = elsewhere;
            await db.SaveChangesAsync();
        }
        var masked = await Json(await m.GetAsync(url));
        Assert.True(masked.GetProperty("procedure").GetProperty("hidden").GetBoolean());
        var kept = await Json(await m.PutAsJsonAsync(url, new { rebuildHours = 3, procedureArticleId = Id(article) }));
        Assert.Equal(Id(article), kept.GetProperty("procedureArticleId").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, new { rebuildHours = 3, procedureArticleId = hiddenArticle })).StatusCode);
    }
}
