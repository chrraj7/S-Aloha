using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Changements, sortie du MVP : CAB (CHG-20), périodes de gel (CHG-25), modèles standard (CHG-26).</summary>
[Collection("api-pratiques")]
public class ChangeGovernanceTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private static object Change(string type, string risk, string? status, DateTime start, int? model = null) => new
    {
        title = $"Gouvernance {type} {risk}", changeType = type, risk, status, standardModelId = model,
        plannedStart = start, plannedEnd = start.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer"
    };

    [Fact]
    public async Task CHG_20_un_changement_normal_a_risque_eleve_est_autorise_par_le_CAB()
    {
        var requester = api.Client("Manager", "chg20.demandeur");
        var slot = DateTime.UtcNow.Date.AddDays(70).AddHours(20);
        var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Normal", "High", null, slot)));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(requester, Id(c));
        await Json(await requester.PutAsJsonAsync(url, Change("Normal", "High", "Assessed", slot)));

        var a = api.Client("Manager", "chg20.cab.a");
        var b = api.Client("Manager", "chg20.cab.b");
        // Un seul gestionnaire n'autorise pas directement ; le demandeur ne siège pas ; un User non plus.
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync(url, Change("Normal", "High", "Authorised", slot))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync($"{url}/approvals", new { approve = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", "chg20.user").PostAsJsonAsync($"{url}/approvals", new { approve = true })).StatusCode);

        var first = await Json(await a.PostAsJsonAsync($"{url}/approvals", new { approve = true, comment = "Plan solide" }));
        Assert.Equal("Assessed", first.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync($"{url}/approvals", new { approve = true })).StatusCode);
        var second = await Json(await b.PostAsJsonAsync($"{url}/approvals", new { approve = true }));
        Assert.Equal("Authorised", second.GetProperty("status").GetString());
        Assert.StartsWith("CAB : ", second.GetProperty("authorizedBy").GetString());
        Assert.Equal(2, (await Json(await requester.GetAsync($"{url}/approvals"))).GetArrayLength());

        // Un seul rejet, motivé, suffit.
        var other = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Normal", "High", null, slot.AddDays(1))));
        await ChangeTestData.LinkCiAsync(requester, Id(other));
        await Json(await requester.PutAsJsonAsync($"/api/changes/{Id(other)}", Change("Normal", "High", "Assessed", slot.AddDays(1))));
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync($"/api/changes/{Id(other)}/approvals", new { approve = false })).StatusCode);
        var rejected = await Json(await a.PostAsJsonAsync($"/api/changes/{Id(other)}/approvals", new { approve = false, comment = "Fenêtre trop courte" }));
        Assert.Equal("Rejected", rejected.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CHG_20_reecrire_un_changement_evalue_efface_les_decisions_du_CAB()
    {
        var requester = api.Client("User", "chg20r.demandeur");
        var slot = DateTime.UtcNow.Date.AddDays(71).AddHours(20);
        object Body(string plan, string title = "Gouvernance CHG-20 réécrit") => new
        {
            title, changeType = "Normal", risk = "High", status = "Assessed",
            plannedStart = slot, plannedEnd = slot.AddHours(2), implementationPlan = plan, backoutPlan = "Restaurer"
        };
        var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Normal", "High", null, slot)));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(requester, Id(c));
        await Json(await requester.PutAsJsonAsync(url, Body("Plan v1")));
        var a = api.Client("Manager", "chg20r.cab.a");
        var b = api.Client("Manager", "chg20r.cab.b");
        await Json(await a.PostAsJsonAsync($"{url}/approvals", new { approve = true, comment = "Plan v1 solide" }));

        // Témoin : le titre se modifie librement, la décision de A reste comptée.
        await Json(await requester.PutAsJsonAsync(url, Body("Plan v1", "Gouvernance CHG-20 renommé")));
        Assert.Equal(1, (await Json(await requester.GetAsync($"{url}/approvals"))).GetArrayLength());

        // #324 : A n'a pas vu le plan v2 ; sa décision est effacée et B seul n'autorise pas.
        var rewritten = await Json(await requester.PutAsJsonAsync(url, Body("Plan v2 tout autre")));
        Assert.Equal("Assessed", rewritten.GetProperty("status").GetString());
        Assert.Equal(0, (await Json(await requester.GetAsync($"{url}/approvals"))).GetArrayLength());
        var afterB = await Json(await b.PostAsJsonAsync($"{url}/approvals", new { approve = true }));
        Assert.Equal("Assessed", afterB.GetProperty("status").GetString());
        var afterA = await Json(await a.PostAsJsonAsync($"{url}/approvals", new { approve = true, comment = "Plan v2 vu" }));
        Assert.Equal("Authorised", afterA.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CHG_07_la_modification_par_un_gestionnaire_ne_contourne_ni_le_CAB_ni_la_separation_des_taches()
    {
        var requester = api.Client("Manager", "chg07.demandeur");
        var a = api.Client("Manager", "chg07.autorite");
        var c = api.Client("Manager", "chg07.autre");
        var slot = DateTime.UtcNow.Date.AddDays(75).AddHours(20);
        object Body(string risk, string? status, string plan = "Appliquer") => new
        {
            title = "Gouvernance CHG-07", changeType = "Normal", risk, status,
            plannedStart = slot, plannedEnd = slot.AddHours(2), implementationPlan = plan, backoutPlan = "Restaurer"
        };
        async Task<string> Authorized()
        {
            var e = await Json(await requester.PostAsJsonAsync("/api/changes", Body("Medium", null)));
            await ChangeTestData.LinkCiAsync(requester, Id(e));
            await Json(await requester.PutAsJsonAsync($"/api/changes/{Id(e)}", Body("Medium", "Assessed")));
            var ok = await Json(await a.PutAsJsonAsync($"/api/changes/{Id(e)}", Body("Medium", "Authorised")));
            Assert.Equal(("Authorised", "chg07.autorite"), (ok.GetProperty("status").GetString(), ok.GetProperty("authorizedBy").GetString()));
            return $"/api/changes/{Id(e)}";
        }
        static (string?, bool) State(JsonElement e) =>
            (e.GetProperty("status").GetString(), e.GetProperty("authorizedAt").ValueKind == JsonValueKind.Null);

        // #209, CHG-20 l'emporte : un gestionnaire qui passe le risque à Élevé renvoie le changement au CAB.
        var url = await Authorized();
        Assert.Equal(("Assessed", true), State(await Json(await a.PutAsJsonAsync(url, Body("High", "Authorised")))));
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync(url, Body("High", "Authorised"))).StatusCode);

        // #210 : le demandeur gestionnaire qui réécrit son changement autorisé le renvoie à l'évaluation.
        url = await Authorized();
        Assert.Equal(("Assessed", true), State(await Json(await requester.PutAsJsonAsync(url, Body("Medium", "Authorised", "Tout autre plan")))));

        // Un autre gestionnaire garde l'exception de CHG-07 : sa modification vaut autorisation, à son nom.
        url = await Authorized();
        var kept = await Json(await c.PutAsJsonAsync(url, Body("Medium", "Authorised", "Plan revu")));
        Assert.Equal(("Authorised", false), State(kept));
        Assert.Equal("chg07.autre", kept.GetProperty("authorizedBy").GetString());
    }

    [Fact]
    public async Task CHG_25_pas_de_planification_dans_une_periode_de_gel_sauf_urgent()
    {
        var m = api.Client("Manager", "chg25.manager");
        var start = DateTime.UtcNow.Date.AddDays(90);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", "chg25.user").PostAsJsonAsync("/api/change-freezes",
            new { start, end = start.AddDays(2), reason = "Clôture" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/change-freezes", new { start, end = start.AddDays(2), reason = "" })).StatusCode);
        var freeze = await Json(await m.PostAsJsonAsync("/api/change-freezes", new { start, end = start.AddDays(2), reason = "Clôture annuelle" }));
        Assert.Contains((await Json(await api.Client("User", "chg25.user").GetAsync($"/api/change-freezes?from={start:yyyy-MM-dd}"))).EnumerateArray(), f => Id(f) == Id(freeze));

        async Task<string> Plan(string type, DateTime slot)
        {
            var requester = api.Client("Manager", $"chg25.{type.ToLower()}");
            var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change(type, "Medium", null, slot)));
            var url = $"/api/changes/{Id(c)}";
            await ChangeTestData.LinkCiAsync(requester, Id(c));
            await Json(await requester.PutAsJsonAsync(url, Change(type, "Medium", "Assessed", slot)));
            await Json(await m.PutAsJsonAsync(url, Change(type, "Medium", "Authorised", slot)));
            var res = await requester.PutAsJsonAsync(url, Change(type, "Medium", "Scheduled", slot));
            return res.StatusCode == HttpStatusCode.OK ? "Scheduled" : (await res.Content.ReadAsStringAsync());
        }
        Assert.Contains("période de gel", await Plan("Normal", start.AddDays(1)));
        Assert.Equal("Scheduled", await Plan("Emergency", start.AddDays(1)));
        Assert.Equal("Scheduled", await Plan("Normal", start.AddDays(3)));
        Assert.Equal(HttpStatusCode.NoContent, (await m.DeleteAsync($"/api/change-freezes/{Id(freeze)}")).StatusCode);
    }

    [Fact]
    public async Task CHG_25_un_changement_urgent_planifie_dans_le_gel_n_y_reste_pas_en_devenant_Normal()
    {
        var m = api.Client("Manager", "chg25t.manager");
        var start = DateTime.UtcNow.Date.AddDays(130);
        var freeze = await Json(await m.PostAsJsonAsync("/api/change-freezes", new { start, end = start.AddDays(2), reason = "Gel de fin d'exercice" }));
        try
        {
            var slot = start.AddDays(1);
            var requester = api.Client("Manager", "chg25t.demandeur");
            var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Emergency", "Medium", null, slot)));
            var url = $"/api/changes/{Id(c)}";
            await ChangeTestData.LinkCiAsync(requester, Id(c));
            await Json(await requester.PutAsJsonAsync(url, Change("Emergency", "Medium", "Assessed", slot)));
            await Json(await m.PutAsJsonAsync(url, Change("Emergency", "Medium", "Authorised", slot)));
            await Json(await requester.PutAsJsonAsync(url, Change("Emergency", "Medium", "Scheduled", slot)));   // l'exception du gel

            // Un gestionnaire qui n'est pas le demandeur le renvoie Normal, sans toucher au créneau : le gel est revérifié.
            var other = api.Client("Manager", "chg25t.autre");
            Assert.Equal(HttpStatusCode.BadRequest, (await other.PutAsJsonAsync(url, Change("Normal", "Medium", "Scheduled", slot))).StatusCode);
            var kept = await Json(await other.GetAsync(url));
            Assert.Equal(("Emergency", "Scheduled"), (kept.GetProperty("changeType").GetString(), kept.GetProperty("status").GetString()));
            // Renvoyé Normal dans l'envoi qui le met en œuvre : refusé aussi, il ne sort pas du gel par là (JERY, #332).
            object Implement(string type) => new
            {
                title = "Gouvernance Urgent Moyen", changeType = type, risk = "Medium", status = "Implemented",
                plannedStart = slot, plannedEnd = slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer", actualStart = slot
            };
            Assert.Equal(HttpStatusCode.BadRequest, (await other.PutAsJsonAsync(url, Implement("Normal"))).StatusCode);
            kept = await Json(await other.GetAsync(url));
            Assert.Equal(("Emergency", "Scheduled"), (kept.GetProperty("changeType").GetString(), kept.GetProperty("status").GetString()));
            // Témoins : resté Urgent, le même envoi passe, puis la mise en œuvre aussi.
            await Json(await other.PutAsJsonAsync(url, Change("Emergency", "Medium", "Scheduled", slot)));
            Assert.Equal("Implemented", (await Json(await other.PutAsJsonAsync(url, Implement("Emergency")))).GetProperty("status").GetString());
        }
        finally { await m.DeleteAsync($"/api/change-freezes/{Id(freeze)}"); }
    }

    [Fact]
    public async Task CHG_26_un_changement_standard_se_cree_depuis_un_modele_actif()
    {
        var m = api.Client("Manager", "chg26.manager");
        var u = api.Client("User", "chg26.user");
        var slot = DateTime.UtcNow.Date.AddDays(100).AddHours(20);
        Assert.Equal(HttpStatusCode.Forbidden, (await u.PostAsJsonAsync("/api/standard-changes",
            new { name = "x", implementationPlan = "p", backoutPlan = "b", risk = "Low" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/standard-changes",
            new { name = "Sans plan", implementationPlan = "", backoutPlan = "", risk = "Low" })).StatusCode);
        var model = await Json(await m.PostAsJsonAsync("/api/standard-changes", new
        {
            name = "Redémarrage planifié d'un serveur", implementationPlan = "Arrêt propre puis redémarrage", backoutPlan = "Rallumer l'ancien nœud", risk = "Low"
        }));

        // Sans modèle : refusé ; avec : pré-autorisé, plans et risque repris du modèle.
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/changes", Change("Standard", "Medium", null, slot))).StatusCode);
        var c = await Json(await u.PostAsJsonAsync("/api/changes", Change("Standard", "High", null, slot, Id(model))));
        Assert.Equal("Authorised", c.GetProperty("status").GetString());
        Assert.Equal("Arrêt propre puis redémarrage", c.GetProperty("implementationPlan").GetString());
        Assert.Equal("Low", c.GetProperty("risk").GetString());

        // Désactivé : plus choisi ; jamais supprimé tant qu'un changement en vient.
        await Json(await m.PutAsJsonAsync($"/api/standard-changes/{Id(model)}", new
        {
            name = "Redémarrage planifié d'un serveur", implementationPlan = "Arrêt propre puis redémarrage", backoutPlan = "Rallumer l'ancien nœud", risk = "Low", active = false
        }));
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/changes", Change("Standard", "Low", null, slot, Id(model)))).StatusCode);
        Assert.DoesNotContain((await Json(await u.GetAsync("/api/standard-changes"))).EnumerateArray(), x => Id(x) == Id(model));
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client().DeleteAsync($"/api/standard-changes/{Id(model)}")).StatusCode);
    }
}
