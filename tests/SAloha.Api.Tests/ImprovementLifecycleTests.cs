using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Continual improvement: source (CSI-10), prioritisation (CSI-12), delay (CSI-21), recurrence (CSI-20, PRB-23).</summary>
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
    public async Task CSI_10_source_and_originating_record()
    {
        var u = api.Client("User", "proposant.csi10");
        var inc = await Json(await u.PostAsJsonAsync("/api/incidents", new { title = "Lenteur VPN", impact = "Low", urgency = "Low" }));
        var a = await Json(await u.PostAsJsonAsync("/api/improvements", Ami("Tunnel VPN", source: "Incident", origin: Ref(inc).ToLower())));
        Assert.Equal("Incident", a.GetProperty("source").GetString());
        var links = await Json(await u.GetAsync($"/api/links?type=improvement&id={Id(a)}"));
        Assert.Contains(links.EnumerateArray(), l => Ref(l) == Ref(inc));
        // By default, a suggestion; unknown source and origin not found refused.
        Assert.Equal("Suggestion", (await Json(await u.PostAsJsonAsync("/api/improvements", Ami("Idée")))).GetProperty("source").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/improvements", Ami("x", source: "Rumeur"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/improvements", Ami("x", origin: "INC-1999-9999"))).StatusCode);
    }

    [Fact]
    public async Task CSI_12_value_and_effort_at_validation_priority_computed()
    {
        var m = api.Client("Manager", "chef.csi12");
        var a = await Json(await m.PostAsJsonAsync("/api/improvements", Ami("Automatiser les comptes")));
        var url = $"/api/improvements/{Id(a)}";
        Assert.Contains("effort", await (await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated"))).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 4, effort: 1))).StatusCode);
        var v = await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 3, effort: 1)));
        Assert.Equal("High", v.GetProperty("priority").GetString());
        var low = await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 1, effort: 3)));
        Assert.Equal("Low", low.GetProperty("priority").GetString());
        var mid = await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes", "Validated", value: 2, effort: 2)));
        Assert.Equal("Medium", mid.GetProperty("priority").GetString());

        // Validated before the rule (without a score): it stays editable.
        await using (var db = api.Database())
        {
            var e = await db.Improvements.FirstAsync(x => x.Id == Id(a));
            e.Value = null; e.Effort = null;
            await db.SaveChangesAsync();
        }
        await Json(await m.PutAsJsonAsync(url, Ami("Automatiser les comptes (retitrée)", "Validated")));
    }

    [Fact]
    public async Task CSI_12_after_validation_only_a_manager_changes_the_score()
    {
        var m = api.Client("Manager", "chef.csi12b");
        var u = api.Client("User", "tiers.csi12b");
        var a = await Json(await u.PostAsJsonAsync("/api/improvements", Ami("Réduire les relances")));
        var url = $"/api/improvements/{Id(a)}";
        // Before validation, the score is free.
        await Json(await u.PutAsJsonAsync(url, Ami("Réduire les relances", value: 2, effort: 2)));
        var v = await Json(await m.PutAsJsonAsync(url, Ami("Réduire les relances", "Validated", value: 1, effort: 3)));
        Assert.Equal("Low", v.GetProperty("priority").GetString());

        // #336: a User rewrites neither the score nor the priority of a validated improvement.
        var raised = await u.PutAsJsonAsync(url, Ami("Réduire les relances", "Validated", value: 3, effort: 1));
        Assert.Equal(HttpStatusCode.BadRequest, raised.StatusCode);
        Assert.Contains("manager's decision", await raised.Content.ReadAsStringAsync());
        var cleared = await u.PutAsJsonAsync(url, new
        {
            title = "Réduire les relances", step = 2, priority = "High", status = "Validated",
            benefit = "b", baseline = "5 j", target = "2 j"
        });
        Assert.Equal(HttpStatusCode.BadRequest, cleared.StatusCode);
        // Control: the same User edits the rest of the record while sending the score back as it is.
        var kept = await Json(await u.PutAsJsonAsync(url, Ami("Réduire les relances (retitrée)", "Validated", value: 1, effort: 3)));
        Assert.Equal(("Low", 1), (kept.GetProperty("priority").GetString(), kept.GetProperty("value").GetInt32()));
        // The manager, however, revises their score.
        var revised = await Json(await m.PutAsJsonAsync(url, Ami("Réduire les relances", "Validated", value: 3, effort: 1)));
        Assert.Equal("High", revised.GetProperty("priority").GetString());
    }

    [Fact]
    public async Task CSI_21_overdue_improvement_followed_up_with_the_owner()
    {
        var m = api.Client("Manager", "chef.csi21");
        var a = await Json(await m.PostAsJsonAsync("/api/improvements", Ami("Monitoring", owner: "porteur.csi21")));
        await Json(await m.PutAsJsonAsync($"/api/improvements/{Id(a)}", Ami("Monitoring", "Validated", value: 2, effort: 2, owner: "porteur.csi21")));
        await Json(await m.PutAsJsonAsync($"/api/improvements/{Id(a)}", Ami("Monitoring", "In progress", value: 2, effort: 2, owner: "porteur.csi21",
            due: DateTime.UtcNow.Date.AddDays(-3))));
        await Json(await api.Client().PostAsync("/api/notifications/run", null));
        var events = (await Json(await api.Client("User", "porteur.csi21").GetAsync("/api/notifications"))).GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("reference").GetString() == Ref(a)).Select(n => n.GetProperty("event").GetString()).ToList();
        Assert.Contains(events, e => e!.StartsWith("Overdue improvement"));
    }

    [Fact]
    public async Task PRB_23_CSI_20_recurrence_after_fix()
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

        // An improvement is proposed, linked to the problem; the managers are alerted.
        var links = await Json(await m.GetAsync($"/api/links?type=problem&id={Id(p)}"));
        var ami = links.EnumerateArray().Single(l => l.GetProperty("type").GetString() == "improvement");
        var improvement = await Json(await m.GetAsync($"/api/improvements/{Id(ami)}"));
        Assert.Equal("Problem", improvement.GetProperty("source").GetString());
        Assert.Equal("Proposed", improvement.GetProperty("status").GetString());
        var other = api.Client("Manager", "autre.chef.prb23");
        var events = (await Json(await other.GetAsync("/api/notifications"))).GetProperty("items").EnumerateArray()
            .Select(n => (Ref: n.GetProperty("reference").GetString(), Event: n.GetProperty("event").GetString())).ToList();
        Assert.Contains((Ref(p), $"Recurrence after fix: {Ref(inc)}"), events);
        Assert.Contains((Ref(improvement), "Improvement proposed"), events);

        // A second incident does not propose a second improvement (one open is enough).
        var inc2 = await Json(await m.PostAsJsonAsync("/api/incidents", new { title = "Encore plein", impact = "Low", urgency = "Low" }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(inc2), toReference = Ref(p) }));
        Assert.Single((await Json(await m.GetAsync($"/api/links?type=problem&id={Id(p)}"))).EnumerateArray(),
            l => l.GetProperty("type").GetString() == "improvement");
    }

    [Fact]
    public async Task CSI_11_the_owner_or_a_manager_commits_and_completes_owner_required()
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

        // A third-party User does not commit someone else's improvement (§ 4: Owner, Manager), even by designating themselves.
        var url = await Validated();
        Assert.Contains("owner", await Refused(await tiers.PutAsJsonAsync(url, Body("In progress"))));
        Assert.Contains("owner", await Refused(await tiers.PutAsJsonAsync(url, Body("In progress", "tiers.csi11p"))));
        Assert.Equal("Validated", (await Json(await m.GetAsync(url))).GetProperty("status").GetString());
        // The owner does; then a third party does not declare it done, the owner does.
        await Json(await porteur.PutAsJsonAsync(url, Body("In progress")));
        Assert.Contains("owner", await Refused(await tiers.PutAsJsonAsync(url, Body("Completed", step: 6, outcome: "fait"))));
        Assert.Equal("Completed", (await Json(await porteur.PutAsJsonAsync(url, Body("Completed", step: 6, outcome: "fait")))).GetProperty("status").GetString());

        // Owner of the group type: a member commits the improvement.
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

        // A manager who is not the owner does.
        await Json(await api.Client("Manager", "gest.csi11p").PutAsJsonAsync(await Validated(), Body("In progress")));

        // "Owner filled in": without an owner, no commitment, even by a manager.
        var none = await Validated(null);
        Assert.Contains("owner", await Refused(await m.PutAsJsonAsync(none, Body("In progress", null))));
        await Json(await m.PutAsJsonAsync(none, Body("In progress")));
    }
}
