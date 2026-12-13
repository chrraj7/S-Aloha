using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>
/// CMDB map and resilience, step 1 (F19): tiers (CAR-01), Data type and its relationships (CAR-02, CAR-03),
/// continuity targets of a service (CAR-04), maps of a service, a CI and the CMDB (CAR-05 to CAR-08), step-by-step
/// degradation (CAR-09), rebuild sheet and restoration tests (CAR-15, CAR-17).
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

    private static object Ci(string title, string type, string tag, string status = "In service") => new
    {
        title = $"{title}-{tag}", ciType = type, environment = "Production", status,
        ownerType = "User", ownerId = $"owner.{tag}", ownerDisplayName = "Propriétaire",
        // An application in service carries its governance (CFG-43); a physical equipment its identification (CFG-44).
        appCode = type == "Application" ? $"APP-{tag}-{title}".ToUpperInvariant() : null,
        businessUnit = type == "Application" ? "Sinistres" : null,
        businessOwnerType = type == "Application" ? "User" : null, businessOwnerId = type == "Application" ? $"metier.{tag}" : null,
        technicalOwnerType = type == "Application" ? "User" : null, technicalOwnerId = type == "Application" ? $"dsi.{tag}" : null,
        criticality = type == "Application" ? "Vital" : null,
        vendor = type is "Network" or "Storage" ? "Dell" : null,
        serialNumber = type is "Network" or "Storage" ? $"SN-{tag}-{title}" : null,
        location = type is "Network" or "Storage" ? "Salle 1" : null,
        rtoHours = type is "Application" or "Data" ? 8 : (int?)null,
        rpoHours = type is "Application" or "Data" ? 2 : (int?)null,
    };

    private async Task<JsonElement> Create(HttpClient c, string title, string type, string tag, string status = "In service") =>
        await Json(await c.PostAsJsonAsync("/api/configuration-items", Ci(title, type, tag, status)));

    private static async Task Relate(HttpClient c, JsonElement source, string type, JsonElement target) =>
        await Json(await c.PostAsJsonAsync($"/api/configuration-items/{Id(source)}/relations", new { type, targetReference = Ref(target) }));

    private async Task<JsonElement> Service(HttpClient m, string tag, int? rto = null, int? rpo = null) =>
        await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = $"Gestion des sinistres {tag}", status = "In service", criticality = "High", serviceHours = "24/7",
            ownerType = "User", ownerId = $"svc.{tag}", ownerDisplayName = "Responsable", rtoHours = rto, rpoHours = rpo,
        }));

    /// <summary>Service ← portal (Supports); portal Reads data; VM Hosts portal; physical host Hosts VM; data Depends on engine.</summary>
    private async Task<(HttpClient M, JsonElement Svc, JsonElement App, JsonElement Data, JsonElement Engine, JsonElement Vm, JsonElement Host)> Setup(string tag)
    {
        var m = api.Client("Manager", $"chef.{tag}");
        var app = await Create(m, "portail", "Application", tag);
        var data = await Create(m, "base-sinistre", "Data", tag);
        var engine = await Create(m, "pg", "Database", tag);
        var vm = await Create(m, "vm", "Server", tag);
        var host = await Create(m, "hote", "Storage", tag);
        await Relate(m, app, "Reads", data);
        await Relate(m, data, "Depends on", engine);
        await Relate(m, vm, "Hosts", app);
        await Relate(m, host, "Hosts", vm);
        var svc = await Service(m, tag, 4, 1);
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(app), toReference = Ref(svc) }));
        return (m, svc, app, data, engine, vm, host);
    }

    private static Dictionary<string, JsonElement> Nodes(JsonElement map) =>
        map.GetProperty("nodes").EnumerateArray().Where(n => !n.GetProperty("hidden").GetBoolean())
            .ToDictionary(n => n.GetProperty("reference").GetString()!);

    [Fact]
    public async Task CAR_02_CAR_03_data_and_their_relationships()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var data = await Create(m, "base-client", "Data", tag);
        Assert.Equal((8, 2), (data.GetProperty("rtoHours").GetInt32(), data.GetProperty("rpoHours").GetInt32()));   // RTO and RPO kept
        var app = await Create(m, "crm", "Application", tag);
        var other = await Create(m, "erp", "Application", tag);
        var srv = await Create(m, "srv", "Server", tag);

        // A data relationship goes from an application to data.
        var wrong = await m.PostAsJsonAsync($"/api/configuration-items/{Id(srv)}/relations", new { type = "Reads", targetReference = Ref(data) });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync($"/api/configuration-items/{Id(app)}/relations", new { type = "Writes", targetReference = Ref(srv) })).StatusCode);
        // A single owner application.
        await Relate(m, app, "Owns", data);
        var second = await m.PostAsJsonAsync($"/api/configuration-items/{Id(other)}/relations", new { type = "Owns", targetReference = Ref(data) });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        await Relate(m, other, "Reads", data);

        // CAR-03: the loss of the data affects the applications that own or read them.
        var impact = await Json(await m.GetAsync($"/api/configuration-items/{Id(data)}/impact"));
        var downstream = impact.GetProperty("downstream").EnumerateArray().Select(Ref).OrderBy(x => x).ToList();
        Assert.Equal(new[] { Ref(app), Ref(other) }.OrderBy(x => x), downstream);
    }

    [Fact]
    public async Task CAR_04_target_RTO_and_RPO_of_the_service()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var svc = await Service(m, tag, 4, 1);
        Assert.Equal((4, 1), (svc.GetProperty("rtoHours").GetInt32(), svc.GetProperty("rpoHours").GetInt32()));
        var bad = await m.PostAsJsonAsync("/api/services", new
        {
            title = $"Négatif {tag}", status = "In design", criticality = "Low", rtoHours = -1,
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task CAR_01_CAR_05_map_of_a_service_in_three_tiers()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, engine, vm, host) = await Setup(tag);
        var retired = await Create(m, "ancien", "Server", tag);
        await Relate(m, retired, "Hosts", app);
        await Json(await m.PutAsJsonAsync($"/api/configuration-items/{Id(retired)}", Ci("ancien", "Server", tag, "Retired")));

        var map = await Json(await m.GetAsync($"/api/services/{Id(svc)}/map"));
        var nodes = Nodes(map);
        Assert.Equal(2, nodes[Ref(svc)].GetProperty("tier").GetInt32());
        Assert.Equal((1, 1), (nodes[Ref(app)].GetProperty("tier").GetInt32(), nodes[Ref(data)].GetProperty("tier").GetInt32()));
        Assert.Equal(new[] { 0, 0, 0 }, new[] { engine, vm, host }.Select(x => nodes[Ref(x)].GetProperty("tier").GetInt32()));
        Assert.False(nodes.ContainsKey(Ref(retired)));   // retired CI excluded
        Assert.Equal((1, 2, 3), (nodes[Ref(app)].GetProperty("distance").GetInt32(), nodes[Ref(vm)].GetProperty("distance").GetInt32(),
            nodes[Ref(host)].GetProperty("distance").GetInt32()));
        var edges = map.GetProperty("edges").EnumerateArray()
            .Select(e => (e.GetProperty("source").GetString(), e.GetProperty("relation").GetString(), e.GetProperty("target").GetString())).ToList();
        Assert.Contains(($"ci:{Id(app)}", "Supports", $"service:{Id(svc)}"), edges);
        Assert.Contains(($"ci:{Id(app)}", "Reads", $"ci:{Id(data)}"), edges);
        Assert.Contains(($"ci:{Id(host)}", "Hosts", $"ci:{Id(vm)}"), edges);
        Assert.False(map.GetProperty("truncated").GetBoolean());
    }

    [Fact]
    public async Task CAR_06_CAR_07_map_of_a_CI_and_of_the_CMDB()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, engine, vm, host) = await Setup(tag);
        // Map of the VM, depth 1: the host (upstream), the portal (downstream) and the affected service.
        var map = Nodes(await Json(await m.GetAsync($"/api/configuration-items/{Id(vm)}/map?depth=1")));
        Assert.Equal(new[] { Ref(app), Ref(host), Ref(svc), Ref(vm) }.OrderBy(x => x), map.Keys.OrderBy(x => x));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.GetAsync($"/api/configuration-items/{Id(vm)}/map?depth=6")).StatusCode);

        // Map of the CMDB, filtered by service then by tier.
        var bySvc = Nodes(await Json(await m.GetAsync($"/api/configuration-items/map?service={Id(svc)}")));
        Assert.Equal(new[] { app, data, engine, vm, host, svc }.Select(Ref).OrderBy(x => x), bySvc.Keys.OrderBy(x => x));
        var tier1 = Nodes(await Json(await m.GetAsync($"/api/configuration-items/map?service={Id(svc)}&tier=1")));
        Assert.Equal(new[] { Ref(app), Ref(data) }.OrderBy(x => x), tier1.Keys.OrderBy(x => x));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.GetAsync("/api/configuration-items/map?tier=3")).StatusCode);
    }

    [Fact]
    public async Task CAR_08_CAR_09_perimeters_and_step_by_step_degradation()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var (m, svc, app, data, engine, vm, host) = await Setup(tag);
        // Before: nothing is out of service.
        Assert.False((await Json(await m.GetAsync($"/api/services/{Id(svc)}/degradation"))).GetProperty("degraded").GetBoolean());

        // The engine, two levels below the service, goes out of service: the service is degraded, with the path.
        await Json(await m.PutAsJsonAsync($"/api/configuration-items/{Id(engine)}", Ci("pg", "Database", tag, "Out of service")));
        var degradation = await Json(await m.GetAsync($"/api/services/{Id(svc)}/degradation"));
        Assert.True(degradation.GetProperty("degraded").GetBoolean());
        var cause = degradation.GetProperty("cis").EnumerateArray().Single();
        Assert.Equal(Ref(engine), Ref(cause));
        Assert.Equal(new[] { Ref(app), Ref(data), Ref(engine) }, cause.GetProperty("path").EnumerateArray().Select(Ref));

        // The VM moves to a perimeter the manager cannot see: it appears without being described, the host stays below it.
        var elsewhere = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Usine {tag}" })));
        await using (var db = api.Database())
        {
            (await db.ConfigurationItems.SingleAsync(c => c.Id == Id(vm))).PerimeterId = elsewhere;
            await db.SaveChangesAsync();
        }
        var map = await Json(await m.GetAsync($"/api/services/{Id(svc)}/map"));
        var hidden = map.GetProperty("nodes").EnumerateArray().Single(n => n.GetProperty("hidden").GetBoolean());
        Assert.Equal((0, "CI in another perimeter", 0), (hidden.GetProperty("id").GetInt32(), hidden.GetProperty("title").GetString(), hidden.GetProperty("tier").GetInt32()));
        Assert.DoesNotContain(map.GetProperty("nodes").EnumerateArray(), n => n.GetProperty("reference").GetString() == Ref(vm));
        Assert.True(Nodes(map).ContainsKey(Ref(host)));
        var key = hidden.GetProperty("key").GetString();
        Assert.Contains(map.GetProperty("edges").EnumerateArray(), e => e.GetProperty("source").GetString() == $"ci:{Id(host)}" && e.GetProperty("target").GetString() == key);
        // The Admin sees the VM.
        Assert.True(Nodes(await Json(await api.Client().GetAsync($"/api/services/{Id(svc)}/map"))).ContainsKey(Ref(vm)));
    }

    [Fact]
    public async Task CAR_15_CAR_17_rebuild_sheet_and_restoration_tests()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var m = api.Client("Manager", $"chef.{tag}");
        var vm = await Create(m, "vm", "Server", tag);
        var url = $"/api/configuration-items/{Id(vm)}/reconstruction";
        var empty = await Json(await m.GetAsync(url));
        Assert.False(empty.GetProperty("complete").GetBoolean());
        Assert.Equal(3, empty.GetProperty("missing").GetArrayLength());

        var article = await Json(await m.PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Reconstruire la VM {tag}", description = "Procedure", articleType = "Solution", content = "1. Restaurer", keywords = "pra",
        }));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, new { rebuildHours = 2.5, automation = "Totale" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, new { rebuildHours = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, new { procedureArticleId = 999999 })).StatusCode);
        var sheet = await Json(await m.PutAsJsonAsync(url, new
        {
            rebuildHours = 2.46, recoverySite = "Site de secours B", procedureArticleId = Id(article),
            automation = "Partial", automationTool = "Terraform", confidence = "Medium",
        }));
        Assert.Equal(2.5m, sheet.GetProperty("rebuildHours").GetDecimal());
        Assert.Equal(Ref(article), sheet.GetProperty("procedure").GetProperty("reference").GetString());
        Assert.Equal(new[] { "restoration test successful within the last 12 months" }, sheet.GetProperty("missing").EnumerateArray().Select(x => x.GetString()));

        // CAR-17: the owner or a manager records a test; another user does not.
        var tests = $"/api/configuration-items/{Id(vm)}/restoration-tests";
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", $"autre.{tag}").PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date, result = "Successful" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddDays(3), result = "Successful" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date, result = "Bof" })).StatusCode);
        // A successful test from 13 months ago is not enough; last week's is.
        var old = await Json(await m.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddMonths(-13), result = "Successful" }));
        Assert.False(old.GetProperty("complete").GetBoolean());
        var owner = api.Client("User", $"owner.{tag}");
        var done = await Json(await owner.PostAsJsonAsync(tests, new { testedOn = DateTime.UtcNow.Date.AddDays(-7), result = "Successful", comment = "Restauration en 2 h" }));
        Assert.True(done.GetProperty("complete").GetBoolean());
        Assert.Equal(2, done.GetProperty("tests").GetArrayLength());
        await using (var db = api.Database())
            Assert.Equal(2, await db.RestorationTests.CountAsync(t => t.ConfigurationItemId == Id(vm)));

        // The procedure moves to a perimeter the manager cannot see, as a draft: the sheet no longer describes it,
        // but saving it again keeps it; designating another invisible one is refused.
        var elsewhere = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Siège {tag}" })));
        var hiddenArticle = Id(await Json(await api.Client().PostAsJsonAsync("/api/knowledge", new
        {
            title = $"Autre procédure {tag}", description = "Procedure", articleType = "Solution", content = "1. Restaurer", keywords = "pra",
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
