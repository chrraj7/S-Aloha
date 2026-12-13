using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Incidents, MVP exit: role of the owner of a major incident and leaving "New" (INC-13), SLA at risk or breached (INC-24).</summary>
[Collection("api-pratiques")]
public class IncidentExitMvpTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private static object Major(string owner, int? perimeterId = null) => new
    {
        title = "INC-13", impact = "High", urgency = "High", isMajor = true, perimeterId,
        ownerType = "User", ownerId = owner, ownerDisplayName = owner
    };

    [Fact]
    public async Task INC_13_the_owner_of_a_major_incident_is_a_manager_of_the_perimeter()
    {
        var m = api.Client("Manager", "inc13.manager");
        // A User of the directory, an unknown account: refused.
        var refused = await m.PostAsJsonAsync("/api/incidents", Major("simple.user"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("manager of the incident's perimeter", await refused.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/incidents", Major("inconnu.x"))).StatusCode);
        // An AD Manager (without assignment: AD role on "Organisation"), an Admin: accepted.
        var inc = await Json(await m.PostAsJsonAsync("/api/incidents", Major("chef.inc13")));
        await Json(await m.PostAsJsonAsync("/api/incidents", Major("admin.inc13")));
        // Directory unreachable: the designation goes through, so as not to block a crisis.
        await Json(await m.PostAsJsonAsync("/api/incidents", Major("annuaire.hs")));

        // An incident that becomes major: its owner is checked too.
        var normal = await Json(await m.PostAsJsonAsync("/api/incidents", new
        {
            title = "INC-13 normal", impact = "Low", urgency = "Low", ownerType = "User", ownerId = "simple.user", ownerDisplayName = "Simple"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PutAsJsonAsync($"/api/incidents/{Id(normal)}", Major("simple.user"))).StatusCode);

        // Role per perimeter (PER-03): Manager through their group on Usine, User elsewhere.
        var admin = api.Client();
        var usine = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = "Usine INC-13" })));
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{usine}/assignments",
            new { principalType = "Group", principalId = "grp-chefs-inc13", principalDisplayName = "Chefs", role = "Manager" }));
        await Json(await admin.PostAsJsonAsync("/api/incidents", Major("tech.inc13@grp-chefs-inc13", usine)));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/incidents", Major("tech.inc13@grp-chefs-inc13"))).StatusCode);

        // An update that keeps the same owner does not check again.
        await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(inc)}", new
        {
            title = "INC-13 renommé", impact = "High", urgency = "High", isMajor = true, ownerType = "User", ownerId = "chef.inc13", ownerDisplayName = "Chef"
        }));
    }

    [Fact]
    public async Task INC_13_a_major_one_without_an_owner_does_not_leave_New()
    {
        // Decision of 2026-10-26 (#200): a major one is declared without an owner, but leaves
        // "New" only with a manager as owner; the console flags it.
        var m = api.Client("Manager", "inc13c.manager");
        object Inc(string? status, string? owner) => new
        {
            title = "INC-13 sans responsable", impact = "High", urgency = "High", isMajor = true, status,
            ownerType = "User", ownerId = owner, ownerDisplayName = owner,
            resolution = status == "Resolved" ? "Rétabli" : null, resolutionCode = status == "Resolved" ? "Fix applied" : null
        };
        var inc = await Json(await m.PostAsJsonAsync("/api/incidents", Inc(null, null)));
        var url = $"/api/incidents/{Id(inc)}";
        string? Status(JsonElement console) => console.GetProperty("management").GetProperty("majorIncidents").EnumerateArray()
            .Single(i => Id(i) == Id(inc)).GetProperty("status").GetString();
        Assert.Equal("Owner to appoint", Status(await Json(await m.GetAsync("/api/console"))));

        // Linked to a problem (INC-15), it is still not resolved without an owner.
        var p = await Json(await m.PostAsJsonAsync("/api/problems", new
        {
            title = "Cause INC-13", description = "d", impact = "Medium", urgency = "Medium", category = "", affectedService = "", source = "Proactive"
        }));
        await Json(await m.PostAsJsonAsync("/api/links", new { fromType = "incident", fromId = Id(inc), toReference = p.GetProperty("reference").GetString() }));
        foreach (var target in new[] { "Resolved", "In progress" })
        {
            var refused = await m.PutAsJsonAsync(url, Inc(target, null));
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Contains("Major incident: appoint a manager", await refused.Content.ReadAsStringAsync());
        }

        // The resolution of a parent does not take it out either: it stays New, listed with its reason (INC-16).
        var parent = await Json(await m.PostAsJsonAsync("/api/incidents", new
        {
            title = "INC-13 parent", impact = "Low", urgency = "Low", ownerType = "User", ownerId = "inc13c.tech", ownerDisplayName = "Tech"
        }));
        await Json(await m.PutAsJsonAsync($"{url}/parent", new { parentReference = parent.GetProperty("reference").GetString() }));
        var resolved = await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(parent)}", new
        {
            title = "INC-13 parent", impact = "Low", urgency = "Low", status = "Resolved", ownerType = "User", ownerId = "inc13c.tech",
            ownerDisplayName = "Tech", resolution = "Rétabli", resolutionCode = "Fix applied"
        }));
        var left = Assert.Single(resolved.GetProperty("unresolvedChildren").EnumerateArray());
        Assert.Equal(inc.GetProperty("reference").GetString(), left.GetProperty("reference").GetString());
        Assert.Contains("owner", left.GetProperty("reason").GetString());
        Assert.Equal("New", (await Json(await m.GetAsync(url))).GetProperty("status").GetString());

        // A manager designated: taking on goes through, the console no longer alerts.
        await Json(await m.PutAsJsonAsync(url, Inc("In progress", "chef.inc13c")));
        Assert.Equal("In progress", Status(await Json(await m.GetAsync("/api/console"))));
    }

    [Fact]
    public async Task INC_24_SLA_state_on_the_record_the_register_and_the_console()
    {
        var m = api.Client("Manager", "inc24.manager");
        object Inc(string title) => new
        {
            title, impact = "Low", urgency = "Low", ownerType = "User", ownerId = "inc24.tech", ownerDisplayName = "Tech"
        };
        var late = await Json(await m.PostAsJsonAsync("/api/incidents", Inc("INC-24 dépassé")));
        var risk = await Json(await m.PostAsJsonAsync("/api/incidents", Inc("INC-24 en risque")));
        var none = await Json(await m.PostAsJsonAsync("/api/incidents", Inc("INC-24 sans SLA")));
        await using (var db = api.Database())
        {
            var now = DateTime.UtcNow;
            var l = await db.Incidents.FirstAsync(x => x.Id == Id(late));
            l.CreatedAt = now.AddHours(-10); l.ResolutionDueAt = now.AddHours(-1);
            var r = await db.Incidents.FirstAsync(x => x.Id == Id(risk));
            r.CreatedAt = now.AddHours(-9); r.ResolutionDueAt = now.AddHours(1);
            await db.SaveChangesAsync();
        }

        Assert.Equal("SLA breached", (await Json(await m.GetAsync($"/api/incidents/{Id(late)}"))).GetProperty("slaState").GetString());
        var list = (await Json(await m.GetAsync("/api/incidents?q=INC-24"))).EnumerateArray().ToList();
        Assert.Equal("SLA at risk", list.Single(i => Id(i) == Id(risk)).GetProperty("slaState").GetString());
        Assert.Equal("No SLA", list.Single(i => Id(i) == Id(none)).GetProperty("slaState").GetString());

        // Console: Urgent of the owner, and of the managers.
        var mine = (await Json(await api.Client("User", "inc24.tech").GetAsync("/api/console"))).GetProperty("mySlaIncidents").EnumerateArray().ToList();
        Assert.Equal([Id(late), Id(risk)], mine.Where(i => Id(i) == Id(late) || Id(i) == Id(risk)).Select(Id).ToList());   // closest due date first
        var managed = (await Json(await m.GetAsync("/api/console"))).GetProperty("management").GetProperty("slaIncidents").EnumerateArray().ToList();
        Assert.Contains(managed, i => Id(i) == Id(late) && i.GetProperty("status").GetString() == "SLA breached");
        Assert.DoesNotContain(managed, i => Id(i) == Id(none));
    }
}
