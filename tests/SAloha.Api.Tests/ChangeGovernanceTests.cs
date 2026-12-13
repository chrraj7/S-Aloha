using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Changes, MVP exit: CAB (CHG-20), freeze periods (CHG-25), standard models (CHG-26).</summary>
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
    public async Task CHG_20_a_normal_high_risk_change_is_authorised_by_the_CAB()
    {
        var requester = api.Client("Manager", "chg20.demandeur");
        var slot = DateTime.UtcNow.Date.AddDays(70).AddHours(20);
        var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Normal", "High", null, slot)));
        var url = $"/api/changes/{Id(c)}";
        await ChangeTestData.LinkCiAsync(requester, Id(c));
        await Json(await requester.PutAsJsonAsync(url, Change("Normal", "High", "Assessed", slot)));

        var a = api.Client("Manager", "chg20.cab.a");
        var b = api.Client("Manager", "chg20.cab.b");
        // A single manager does not authorise directly; the requester does not sit; a User neither.
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync(url, Change("Normal", "High", "Authorised", slot))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync($"{url}/approvals", new { approve = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("User", "chg20.user").PostAsJsonAsync($"{url}/approvals", new { approve = true })).StatusCode);

        var first = await Json(await a.PostAsJsonAsync($"{url}/approvals", new { approve = true, comment = "Plan solide" }));
        Assert.Equal("Assessed", first.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync($"{url}/approvals", new { approve = true })).StatusCode);
        var second = await Json(await b.PostAsJsonAsync($"{url}/approvals", new { approve = true }));
        Assert.Equal("Authorised", second.GetProperty("status").GetString());
        Assert.StartsWith("CAB: ", second.GetProperty("authorizedBy").GetString());
        Assert.Equal(2, (await Json(await requester.GetAsync($"{url}/approvals"))).GetArrayLength());

        // A single reasoned rejection is enough.
        var other = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Normal", "High", null, slot.AddDays(1))));
        await ChangeTestData.LinkCiAsync(requester, Id(other));
        await Json(await requester.PutAsJsonAsync($"/api/changes/{Id(other)}", Change("Normal", "High", "Assessed", slot.AddDays(1))));
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync($"/api/changes/{Id(other)}/approvals", new { approve = false })).StatusCode);
        var rejected = await Json(await a.PostAsJsonAsync($"/api/changes/{Id(other)}/approvals", new { approve = false, comment = "Fenêtre trop courte" }));
        Assert.Equal("Rejected", rejected.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CHG_20_rewriting_an_assessed_change_clears_the_CAB_decisions()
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

        // Control: the title can be edited freely, A's decision still counts.
        await Json(await requester.PutAsJsonAsync(url, Body("Plan v1", "Gouvernance CHG-20 renommé")));
        Assert.Equal(1, (await Json(await requester.GetAsync($"{url}/approvals"))).GetArrayLength());

        // #324: A has not seen plan v2; their decision is cleared and B alone does not authorise.
        var rewritten = await Json(await requester.PutAsJsonAsync(url, Body("Plan v2 tout autre")));
        Assert.Equal("Assessed", rewritten.GetProperty("status").GetString());
        Assert.Equal(0, (await Json(await requester.GetAsync($"{url}/approvals"))).GetArrayLength());
        var afterB = await Json(await b.PostAsJsonAsync($"{url}/approvals", new { approve = true }));
        Assert.Equal("Assessed", afterB.GetProperty("status").GetString());
        var afterA = await Json(await a.PostAsJsonAsync($"{url}/approvals", new { approve = true, comment = "Plan v2 vu" }));
        Assert.Equal("Authorised", afterA.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CHG_07_an_update_by_a_manager_bypasses_neither_the_CAB_nor_the_separation_of_duties()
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

        // #209, CHG-20 wins: a manager who raises the risk to High sends the change back to the CAB.
        var url = await Authorized();
        Assert.Equal(("Assessed", true), State(await Json(await a.PutAsJsonAsync(url, Body("High", "Authorised")))));
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync(url, Body("High", "Authorised"))).StatusCode);

        // #210: the manager requester who rewrites their authorised change sends it back to assessment.
        url = await Authorized();
        Assert.Equal(("Assessed", true), State(await Json(await requester.PutAsJsonAsync(url, Body("Medium", "Authorised", "Tout autre plan")))));

        // Another manager keeps the CHG-07 exception: their update counts as authorisation, in their name.
        url = await Authorized();
        var kept = await Json(await c.PutAsJsonAsync(url, Body("Medium", "Authorised", "Plan revu")));
        Assert.Equal(("Authorised", false), State(kept));
        Assert.Equal("chg07.autre", kept.GetProperty("authorizedBy").GetString());
    }

    [Fact]
    public async Task CHG_25_no_scheduling_in_a_freeze_period_except_emergency()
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
        Assert.Contains("freeze period", await Plan("Normal", start.AddDays(1)));
        Assert.Equal("Scheduled", await Plan("Emergency", start.AddDays(1)));
        Assert.Equal("Scheduled", await Plan("Normal", start.AddDays(3)));
        Assert.Equal(HttpStatusCode.NoContent, (await m.DeleteAsync($"/api/change-freezes/{Id(freeze)}")).StatusCode);
    }

    [Fact]
    public async Task CHG_25_an_emergency_change_scheduled_in_the_freeze_does_not_stay_there_by_becoming_Normal()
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
            await Json(await requester.PutAsJsonAsync(url, Change("Emergency", "Medium", "Scheduled", slot)));   // the freeze exception

            // A manager who is not the requester sends it back to Normal, without touching the slot: the freeze is checked again.
            var other = api.Client("Manager", "chg25t.autre");
            Assert.Equal(HttpStatusCode.BadRequest, (await other.PutAsJsonAsync(url, Change("Normal", "Medium", "Scheduled", slot))).StatusCode);
            var kept = await Json(await other.GetAsync(url));
            Assert.Equal(("Emergency", "Scheduled"), (kept.GetProperty("changeType").GetString(), kept.GetProperty("status").GetString()));
            // Sent back to Normal in the submission that implements it: refused too, it does not get out of the freeze that way (JERY, #332).
            object Implement(string type) => new
            {
                title = "Gouvernance Urgent Moyen", changeType = type, risk = "Medium", status = "Implemented",
                plannedStart = slot, plannedEnd = slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer", actualStart = slot
            };
            Assert.Equal(HttpStatusCode.BadRequest, (await other.PutAsJsonAsync(url, Implement("Normal"))).StatusCode);
            kept = await Json(await other.GetAsync(url));
            Assert.Equal(("Emergency", "Scheduled"), (kept.GetProperty("changeType").GetString(), kept.GetProperty("status").GetString()));
            // Controls: still Emergency, the same submission goes through, then the implementation too.
            await Json(await other.PutAsJsonAsync(url, Change("Emergency", "Medium", "Scheduled", slot)));
            Assert.Equal("Implemented", (await Json(await other.PutAsJsonAsync(url, Implement("Emergency")))).GetProperty("status").GetString());
        }
        finally { await m.DeleteAsync($"/api/change-freezes/{Id(freeze)}"); }
    }

    [Fact]
    public async Task CHG_26_a_standard_change_is_created_from_an_active_model()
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

        // Without a model: refused; with one: pre-authorised, plans and risk taken from the model.
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/changes", Change("Standard", "Medium", null, slot))).StatusCode);
        var c = await Json(await u.PostAsJsonAsync("/api/changes", Change("Standard", "High", null, slot, Id(model))));
        Assert.Equal("Authorised", c.GetProperty("status").GetString());
        Assert.Equal("Arrêt propre puis redémarrage", c.GetProperty("implementationPlan").GetString());
        Assert.Equal("Low", c.GetProperty("risk").GetString());

        // Disabled: no longer chosen; never deleted as long as a change comes from it.
        await Json(await m.PutAsJsonAsync($"/api/standard-changes/{Id(model)}", new
        {
            name = "Redémarrage planifié d'un serveur", implementationPlan = "Arrêt propre puis redémarrage", backoutPlan = "Rallumer l'ancien nœud", risk = "Low", active = false
        }));
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/changes", Change("Standard", "Low", null, slot, Id(model)))).StatusCode);
        Assert.DoesNotContain((await Json(await u.GetAsync("/api/standard-changes"))).EnumerateArray(), x => Id(x) == Id(model));
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client().DeleteAsync($"/api/standard-changes/{Id(model)}")).StatusCode);
    }
}
