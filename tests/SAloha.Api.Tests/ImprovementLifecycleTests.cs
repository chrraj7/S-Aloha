using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Amélioration continue : source (CSI-10), priorisation (CSI-12), retard (CSI-21), récurrence (CSI-20, PRB-23).</summary>
[Collection("api-pratiques")]
public class ImprovementLifecycleTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static object Ami(string title, string? status = null, string? source = null, int? value = null, int? effort = null,
        string? origin = null, DateTime? due = null, string? owner = null) => new
        {
            title, step = 2, priority = "Medium", status, benefit = "b", baseline = "5 j", target = "2 j",
            source, value, effort, originReference = origin, dueDate = due,
            ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
        };

    [Fact]
    public async Task CSI_10_source_et_enregistrement_d_origine()
    {
        var u = api.Client("User", "proposant.csi10");
        var inc = await Json(await u.PostAsJsonAsync("/api/incidents", new { title = "Lenteur VPN", impact = "Low", urgency = "Low" }));
        var a = await Json(await u.PostAsJsonAsync("/api/improvements", Ami("Tunnel VPN", source: "Incident", origin: Ref(inc).ToLower())));
        Assert.Equal("Incident", a.GetProperty("source").GetString());
        var links = await Json(await u.GetAsync($"/api/links?type=improvement&id={Id(a)}"));
        Assert.Contains(links.EnumerateArray(), l => Ref(l) == Ref(inc));
        // Par défaut, une suggestion ; source inconnue et origine introuvable refusées.
        Assert.Equal("Suggestion", (await Json(await u.PostAsJsonAsync("/api/improvements", Ami("Idée")))).GetProperty("source").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/improvements", Ami("x", source: "Rumeur"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/improvements", Ami("x", origin: "INC-1999-9999"))).StatusCode);
    }

    [Fact]
    public async Task CSI_12_valeur_et_effort_a_la_validation_priorite_calculee()
    {
        var m = api.Client("Manager", "chef.csi12");
        var a = await Json(await m.PostAsJsonAsync("/api/improvements", Ami("Automatiser les comptes")));
        var url = $"/api/improvements/{Id(a)}";
        Assert.Contains("valeur et l'effort", await (await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated"))).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 4, effort: 1))).StatusCode);
        var v = await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 3, effort: 1)));
        Assert.Equal("High", v.GetProperty("priority").GetString());
        var low = await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 1, effort: 3)));
        Assert.Equal("Low", low.GetProperty("priority").GetString());
        var mid = await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 2, effort: 2)));
        Assert.Equal("Medium", mid.GetProperty("priority").GetString());

        // Validée avant la règle (sans note) : elle reste modifiable.
        await using (var db = api.Database())
        {
            var e = await db.Improvements.FirstAsync(x => x.Id == Id(a));
            e.Value = null; e.Effort = null;
            await db.SaveChangesAsync();
        }
        await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes (retitrée)", "Validated")));
    }

    [Fact]
    public async Task CSI_12_apres_la_validation_seul_un_gestionnaire_change_la_note()
    {
        var m = api.Client("Manager", "chef.csi12b");
        var u = api.Client("User", "tiers.csi12b");
        var a = await Json(await u.PostAsJsonAsync("/api/improvements", Ami("Réduire les relances")));
        var url = $"/api/improvements/{Id(a)}";
        // Avant la validation, la note est libre.
        await Json(await u.PutAsJsonAsync(url, Ami("Réduire les relances", value: 2, effort: 2)));
        var v = await Json(await m.PutAsJsonAsync(url, Ami("Réduire les relances", "Validated", value: 1, effort: 3)));
        Assert.Equal("Low", v.GetProperty("priority").GetString());

        // #336 : un User ne réécrit ni la note ni la priorité d'une amélioration validée.
        var raised = await u.PutAsJsonAsync(url, Ami("Réduire les relances", "Validated", value: 3, effort: 1));
        Assert.Equal(HttpStatusCode.BadRequest, raised.StatusCode);
        Assert.Contains("décision de gestionnaire", await raised.Content.ReadAsStringAsync());
        var cleared = await u.PutAsJsonAsync(url, new
        {
            title = "Réduire les relances", step = 2, priority = "High", status = "Validated",
            benefit = "b", baseline = "5 j", target = "2 j"
        });
        Assert.Equal(HttpStatusCode.BadRequest, cleared.StatusCode);
        // Témoin : le même User modifie le reste de la fiche en renvoyant la note telle quelle.
        var kept = await Json(await u.PutAsJsonAsync(url, Ami("Réduire les relances (retitrée)", "Validated", value: 1, effort: 3)));
        Assert.Equal(("Low", 1), (kept.GetProperty("priority").GetString(), kept.GetProperty("value").GetInt32()));
        // Le gestionnaire, lui, revoit sa note.
        var revised = await Json(await m.PutAsJsonAsync(url, Ami("Réduire les relances", "Validated", value: 3, effort: 1)));
        Assert.Equal("High", revised.GetProperty("priority").GetString());
    }

    [Fact]
    public async Task CSI_21_amelioration_en_retard_relancee_au_porteur()
    {
        var m = api.Client("Manager", "chef.csi21");
        var a = await Json(await m.PostAsJsonAsync("/api/improvements", Ami("Monitoring", owner: "porteur.csi21")));
        await Json(await m.PutAsJsonAsync($"/api/improvements/{Id(a)}", Ami("Monitoring", "Validated", value: 2, effort: 2, owner: "porteur.csi21")));
        await Json(await m.PutAsJsonAsync($"/api/improvements/{Id(a)}", Ami("Monitoring", "In progress", value: 2, effort: 2, owner: "porteur.csi21",
            due: DateTime.UtcNow.Date.AddDays(-3))));
        await Json(await api.Client().PostAsync("/api/notifications/run", null));
        var events = (await Json(await api.Client("User", "porteur.csi21").GetAsync("/api/notifications"))).GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("reference").GetString() == Ref(a)).Select(n => n.GetProperty("event").GetString()).ToList();
        Assert.Contains(events, e => e!.StartsWith("Amélioration en retard"));
    }

    [Fact]
    public async Task PRB_23_CSI_20_recurrence_apres_correctif()
    {
        var m = api.Client("Manager", "chef.prb23");
        var p = await Json(await m.PostAsJsonAsync("/api/problems", new
        {
            title = "Saturation disque", description = "d", impact = "Medium", urgency = "Medium", category = "c", affectedService = "s"
        }));
        await using (var db = api.Database())
        {
            (await db.Problems.FirstAsync(x => x.Id == Id(p))).Status = "Resolved";
            await db.SaveChangesAsync();
        }
        var inc = await Json(await m.PostAsJsonAsync("/api/incidents", new { title = "Disque plein à nouveau", impact = "Low", urgency = "Low" }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(inc), toReference = Ref(p) }));

        // Une amélioration est proposée, reliée au problème ; les gestionnaires sont alertés.
        var links = await Json(await m.GetAsync($"/api/links?type=problem&id={Id(p)}"));
        var ami = links.EnumerateArray().Single(l => l.GetProperty("type").GetString() == "improvement");
        var improvement = await Json(await m.GetAsync($"/api/improvements/{Id(ami)}"));
        Assert.Equal("Problem", improvement.GetProperty("source").GetString());
        Assert.Equal("Proposed", improvement.GetProperty("status").GetString());
        var other = api.Client("Manager", "autre.chef.prb23");
        var events = (await Json(await other.GetAsync("/api/notifications"))).GetProperty("items").EnumerateArray()
            .Select(n => (Ref: n.GetProperty("reference").GetString(), Event: n.GetProperty("event").GetString())).ToList();
        Assert.Contains((Ref(p), $"Récurrence après correctif : {Ref(inc)}"), events);
        Assert.Contains((Ref(improvement), "Amélioration proposée"), events);

        // Un second incident ne propose pas une seconde amélioration (une ouverte suffit).
        var inc2 = await Json(await m.PostAsJsonAsync("/api/incidents", new { title = "Encore plein", impact = "Low", urgency = "Low" }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(inc2), toReference = Ref(p) }));
        Assert.Single((await Json(await m.GetAsync($"/api/links?type=problem&id={Id(p)}"))).EnumerateArray(),
            l => l.GetProperty("type").GetString() == "improvement");
    }

    [Fact]
    public async Task CSI_11_le_porteur_ou_un_gestionnaire_engage_et_realise_porteur_exige()
    {
        var m = api.Client("Manager", "chef.csi11p");
        object Body(string status, string? owner = "porteur.csi11p", int step = 5, string? outcome = null) => new
        {
            title = "Supervision des sauvegardes", step, priority = "Medium", status, benefit = "b", baseline = "5 j", target = "2 j",
            value = 2, effort = 2, outcome, ownerType = owner is null ? null : "User", ownerId = owner, ownerDisplayName = owner
        };
        async Task<string> Validated(string? owner = "porteur.csi11p")
        {
            var a = await Json(await m.PostAsJsonAsync("/api/improvements", Body("Proposed", owner)));
            var url = $"/api/improvements/{Id(a)}";
            await Json(await m.PutAsJsonAsync(url, Body("Validated", owner)));
            return url;
        }
        async Task<string> Refused(HttpResponseMessage res)
        {
            var body = await res.Content.ReadAsStringAsync();
            Assert.True(res.StatusCode == HttpStatusCode.BadRequest, $"Attendu 400, reçu {(int)res.StatusCode} : {body}");
            return body;
        }
        var tiers = api.Client("User", "tiers.csi11p");
        var porteur = api.Client("User", "porteur.csi11p");

        // Un User tiers n'engage pas l'amélioration d'un autre (§ 4 : Porteur, Manager), même en se désignant.
        var url = await Validated();
        Assert.Contains("porteur", await Refused(await tiers.PutAsJsonAsync(url, Body("In progress"))));
        Assert.Contains("porteur", await Refused(await tiers.PutAsJsonAsync(url, Body("In progress", "tiers.csi11p"))));
        Assert.Equal("Validated", (await Json(await m.GetAsync(url))).GetProperty("status").GetString());
        // Le porteur, oui ; puis un tiers ne la déclare pas réalisée, le porteur si.
        await Json(await porteur.PutAsJsonAsync(url, Body("In progress")));
        Assert.Contains("porteur", await Refused(await tiers.PutAsJsonAsync(url, Body("Completed", step: 6, outcome: "fait"))));
        Assert.Equal("Completed", (await Json(await porteur.PutAsJsonAsync(url, Body("Completed", step: 6, outcome: "fait")))).GetProperty("status").GetString());

        // Porteur de type groupe : un membre engage l'amélioration.
        var g = await Json(await m.PostAsJsonAsync("/api/improvements", new
        {
            title = "Revue des accès", step = 2, priority = "Medium", benefit = "b", baseline = "5 j", target = "2 j",
            value = 2, effort = 2, ownerType = "Group", ownerId = "GRP-CSI11P", ownerDisplayName = "GRP-CSI11P"
        }));
        var gurl = $"/api/improvements/{Id(g)}";
        object Grp(string status) => new
        {
            title = "Revue des accès", step = 2, priority = "Medium", status, benefit = "b", baseline = "5 j", target = "2 j",
            value = 2, effort = 2, ownerType = "Group", ownerId = "GRP-CSI11P", ownerDisplayName = "GRP-CSI11P"
        };
        await Json(await m.PutAsJsonAsync(gurl, Grp("Validated")));
        await Json(await api.Client("User", "membre.csi11p", "GRP-CSI11P").PutAsJsonAsync(gurl, Grp("In progress")));

        // Un gestionnaire qui n'est pas le porteur, oui.
        await Json(await api.Client("Manager", "gest.csi11p").PutAsJsonAsync(await Validated(), Body("In progress")));

        // « Porteur renseigné » : sans porteur, pas d'engagement, même par un gestionnaire.
        var none = await Validated(null);
        Assert.Contains("porteur", await Refused(await m.PutAsJsonAsync(none, Body("In progress", null))));
        await Json(await m.PutAsJsonAsync(none, Body("In progress")));
    }
}
