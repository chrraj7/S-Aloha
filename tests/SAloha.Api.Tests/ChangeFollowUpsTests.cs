using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Changes, batch 2: commented conflict (CHG-22), follow-ups (CHG-30, CHG-31), share of emergency ones (CHG-32).</summary>
[Collection("api-pratiques")]
public class ChangeFollowUpsTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static object Change(string title, string type, string risk, string? status, DateTime start, string owner,
        int? model = null, string? conflictComment = null, DateTime? actualStart = null) => new
        {
            title, changeType = type, risk, status, standardModelId = model, ownerType = "User", ownerId = owner, ownerDisplayName = owner,
            plannedStart = start, plannedEnd = start.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer",
            conflictComment, actualStart
        };

    private static async Task Link(HttpClient c, int change, string ciReference) =>
        await Json(await c.PostAsJsonAsync("/api/links", new { fromType = "change", fromId = change, toReference = ciReference }));

    private static async Task<string> Ci(HttpClient c, string name) => Ref(await Json(await c.PostAsJsonAsync("/api/configuration-items", new
    {
        title = name, ciType = "Server", environment = "Production", location = "Test", status = "In service",
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner"
    })));

    [Fact]
    public async Task CHG_22_authorising_a_change_in_conflict_requires_a_comment()
    {
        var requester = api.Client("Manager", "chg22.demandeur");
        var authority = api.Client("Manager", "chg22.autorite");
        var slot = DateTime.UtcNow.Date.AddDays(80).AddHours(20);
        var ci = await Ci(requester, $"chg22-{Guid.NewGuid():N}"[..14]);
        var other = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Conflit 22 autre", "Normal", "Medium", null, slot.AddHours(1), "chg22.demandeur")));
        await Link(requester, Id(other), ci);
        var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Conflit 22", "Normal", "Medium", null, slot, "chg22.demandeur")));
        var url = $"/api/changes/{Id(c)}";
        await Link(requester, Id(c), ci);
        await Json(await requester.PutAsJsonAsync(url, Change("Conflit 22", "Normal", "Medium", "Assessed", slot, "chg22.demandeur")));

        var refused = await authority.PutAsJsonAsync(url, Change("Conflit 22", "Normal", "Medium", "Authorised", slot, "chg22.demandeur"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains(Ref(other), await refused.Content.ReadAsStringAsync());
        var ok = await Json(await authority.PutAsJsonAsync(url, Change("Conflit 22", "Normal", "Medium", "Authorised", slot, "chg22.demandeur",
            conflictComment: "Même équipe d'intervention, enchaînement prévu")));
        Assert.Equal(("Authorised", "Même équipe d'intervention, enchaînement prévu"),
            (ok.GetProperty("status").GetString(), ok.GetProperty("conflictComment").GetString()));

        // CAB: an approval of a change in conflict is commented too.
        var cab = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Conflit 22 CAB", "Normal", "High", null, slot, "chg22.demandeur")));
        await Link(requester, Id(cab), ci);
        await Json(await requester.PutAsJsonAsync($"/api/changes/{Id(cab)}", Change("Conflit 22 CAB", "Normal", "High", "Assessed", slot, "chg22.demandeur")));
        Assert.Equal(HttpStatusCode.BadRequest, (await authority.PostAsJsonAsync($"/api/changes/{Id(cab)}/approvals", new { approve = true })).StatusCode);
        await Json(await authority.PostAsJsonAsync($"/api/changes/{Id(cab)}/approvals", new { approve = true, comment = "Conflit accepté" }));
    }

    [Fact]
    public async Task CHG_22_a_manager_who_reschedules_into_a_conflict_without_a_comment_sends_it_back_to_assessment()
    {
        var requester = api.Client("Manager", "chg22r.demandeur");
        var authority = api.Client("Manager", "chg22r.autorite");
        var slot = DateTime.UtcNow.Date.AddDays(85).AddHours(20);
        var ci = await Ci(requester, $"chg22r-{Guid.NewGuid():N}"[..15]);
        var other = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Replanif 22 autre", "Normal", "Medium", null, slot, "chg22r.demandeur")));
        await Link(requester, Id(other), ci);
        async Task<string> Authorized()
        {
            var c = await Json(await requester.PostAsJsonAsync("/api/changes", Change("Replanif 22", "Normal", "Medium", null, slot.AddDays(1), "chg22r.demandeur")));
            await Link(requester, Id(c), ci);
            await Json(await requester.PutAsJsonAsync($"/api/changes/{Id(c)}", Change("Replanif 22", "Normal", "Medium", "Assessed", slot.AddDays(1), "chg22r.demandeur")));
            await Json(await authority.PutAsJsonAsync($"/api/changes/{Id(c)}", Change("Replanif 22", "Normal", "Medium", "Authorised", slot.AddDays(1), "chg22r.demandeur")));
            return $"/api/changes/{Id(c)}";
        }

        // Rescheduled onto the other change's slot, without a comment: back to Assessed.
        var url = await Authorized();
        var moved = await Json(await authority.PutAsJsonAsync(url, Change("Replanif 22", "Normal", "Medium", "Authorised", slot.AddHours(1), "chg22r.demandeur")));
        Assert.Equal("Assessed", moved.GetProperty("status").GetString());
        // With the authority's comment, the update counts as authorisation (CHG-07).
        url = await Authorized();
        var commented = await Json(await authority.PutAsJsonAsync(url, Change("Replanif 22", "Normal", "Medium", "Authorised", slot.AddHours(1), "chg22r.demandeur",
            conflictComment: "Enchaînement prévu avec l'autre intervention")));
        Assert.Equal("Authorised", commented.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CHG_30_CHG_31_changes_to_follow_up_for_the_owner_and_the_managers()
    {
        var owner = api.Client("User", "chg30.responsable");
        var model = await ChangeTestData.StandardModelIdAsync(api);
        // CHG-30: scheduled, planned end passed, never implemented.
        var past = DateTime.UtcNow.AddDays(-1).AddHours(-3);
        var late = await Json(await owner.PostAsJsonAsync("/api/changes", Change("Relance 30", "Standard", "Low", null, past, "chg30.responsable", model)));
        await Json(await owner.PutAsJsonAsync($"/api/changes/{Id(late)}", Change("Relance 30", "Standard", "Low", "Scheduled", past, "chg30.responsable", model)));
        // CHG-31: implemented more than 2 working days ago, not closed.
        var start = DateTime.UtcNow.AddDays(-6);
        var open = await Json(await owner.PostAsJsonAsync("/api/changes", Change("Relance 31", "Standard", "Low", null, start, "chg30.responsable", model)));
        await Json(await owner.PutAsJsonAsync($"/api/changes/{Id(open)}", Change("Relance 31", "Standard", "Low", "Scheduled", start, "chg30.responsable", model)));
        await Json(await owner.PutAsJsonAsync($"/api/changes/{Id(open)}",
            Change("Relance 31", "Standard", "Low", "Implemented", start, "chg30.responsable", model, actualStart: start)));
        await using (var db = api.Database())
        {
            var c = await db.Changes.SingleAsync(x => x.Id == Id(open));
            c.ImplementedAt = start;
            await db.SaveChangesAsync();
        }
        // A recent change is not followed up.
        var fresh = await Json(await owner.PostAsJsonAsync("/api/changes", Change("Pas de relance", "Standard", "Low", null,
            DateTime.UtcNow.AddDays(3), "chg30.responsable", model)));

        var mine = (await Json(await owner.GetAsync("/api/console"))).GetProperty("myChangeFollowUps").EnumerateArray().ToList();
        Assert.Contains(mine, i => Id(i) == Id(late) && i.GetProperty("status").GetString()!.StartsWith("Planned end passed"));
        Assert.Contains(mine, i => Id(i) == Id(open) && i.GetProperty("status").GetString()!.StartsWith("Implemented for more than 2 working days"));
        Assert.DoesNotContain(mine, i => Id(i) == Id(fresh));
        var managed = (await Json(await api.Client("Manager", "chg30.chef").GetAsync("/api/console")))
            .GetProperty("management").GetProperty("changeFollowUps").EnumerateArray();
        Assert.Contains(managed, i => Id(i) == Id(late));
        Assert.Equal("Planned end passed without implementation",
            (await Json(await owner.GetAsync($"/api/changes/{Id(late)}"))).GetProperty("followUp").GetString());

        // Notification to the owner, once per motif.
        await Json(await api.Client("Admin", "admin.chg30").PostAsync("/api/notifications/run", null));
        await Json(await api.Client("Admin", "admin.chg30").PostAsync("/api/notifications/run", null));
        await using var check = api.Database();
        Assert.Equal(1, await check.Notifications.CountAsync(n => n.TargetType == "change" && n.TargetId == Id(late)
                                                                 && n.Event == "Planned end passed without implementation"));
    }

    [Fact]
    public async Task CHG_32_share_of_emergency_changes_per_month()
    {
        var c = api.Client("Manager", "chg32.chef");
        await Json(await c.PostAsJsonAsync("/api/changes", Change("Urgent 32", "Emergency", "Medium", null, DateTime.UtcNow.AddDays(2), "chg32.chef")));
        var kpis = (await Json(await c.GetAsync("/api/reports/dashboard/changes-projects"))).GetProperty("kpis");
        Assert.True(kpis.GetProperty("urgentShare").GetDouble() > 0);
        var month = kpis.GetProperty("urgentByMonth").EnumerateArray().Single(m => m.GetProperty("month").GetString() == DateTime.UtcNow.ToString("yyyy-MM"));
        Assert.True(month.GetProperty("urgent").GetInt32() >= 1 && month.GetProperty("total").GetInt32() >= month.GetProperty("urgent").GetInt32());
    }
}
