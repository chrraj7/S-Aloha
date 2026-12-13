using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Requests, MVP exit: catalogue (REQ-20), pre-approval (REQ-21), due date (REQ-22), fulfilment group (REQ-23), delay (REQ-30).</summary>
[Collection("api-pratiques")]
public class RequestCatalogTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private static object Item(string name, bool approval, int? hours = null, string? group = null, int? serviceId = null, bool active = true) =>
        new { name, description = "Modèle de test", serviceId, requiresApproval = approval, targetHours = hours, fulfillmentGroup = group, active };

    [Fact]
    public async Task REQ_20_catalogue_maintained_by_the_managers()
    {
        var m = api.Client("Manager", "req20.manager");
        var u = api.Client("User", "req20.user");
        Assert.Equal(HttpStatusCode.Forbidden, (await u.PostAsJsonAsync("/api/request-catalog", Item("Accès VPN", true))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/request-catalog", Item("", true))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await m.PostAsJsonAsync("/api/request-catalog", Item("Délai nul", true, hours: 0))).StatusCode);
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", Item("REQ-20 Accès VPN", true)));

        // A request from the template takes its requested item.
        var req = await Json(await u.PostAsJsonAsync("/api/requests", new { title = "VPN pour le télétravail", catalogItemId = Id(item) }));
        Assert.Equal("REQ-20 Accès VPN", req.GetProperty("requestedItem").GetString());
        Assert.Equal("Submitted", req.GetProperty("status").GetString());

        // Disabled: no longer offered, no longer chosen; never deleted as long as a request comes from it.
        await Json(await m.PutAsJsonAsync($"/api/request-catalog/{Id(item)}", Item("REQ-20 Accès VPN", true, active: false)));
        Assert.DoesNotContain((await Json(await u.GetAsync("/api/request-catalog"))).EnumerateArray(), x => Id(x) == Id(item));
        Assert.Contains((await Json(await u.GetAsync("/api/request-catalog?all=true"))).EnumerateArray(), x => Id(x) == Id(item));
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/requests", new { title = "Encore", catalogItemId = Id(item) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client().DeleteAsync($"/api/request-catalog/{Id(item)}")).StatusCode);
        // Without a template or an item: 400; without a template but with an item: free request.
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PostAsJsonAsync("/api/requests", new { title = "Rien" })).StatusCode);
        await Json(await u.PostAsJsonAsync("/api/requests", new { title = "Libre", requestedItem = "Écran" }));
    }

    [Fact]
    public async Task REQ_21_22_23_pre_approved_due_date_and_fulfilment_group()
    {
        var m = api.Client("Manager", "req21.manager");
        var u = api.Client("User", "req21.user");
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", Item("REQ-21 Clavier", false, hours: 24, group: "GRP-SUPPORT-REQ21")));

        var before = DateTime.UtcNow;
        var req = await Json(await u.PostAsJsonAsync("/api/requests", new { title = "Clavier cassé", catalogItemId = Id(item) }));
        Assert.Equal("Approved", req.GetProperty("status").GetString());
        Assert.Equal("Pre-approved template", req.GetProperty("approvedBy").GetString());
        Assert.Equal("GRP-SUPPORT-REQ21", req.GetProperty("ownerId").GetString());
        Assert.Equal("Group", req.GetProperty("ownerType").GetString());
        Assert.InRange(req.GetProperty("dueDate").GetDateTime().ToUniversalTime(), before.AddHours(24).AddSeconds(-5), DateTime.UtcNow.AddHours(24).AddSeconds(5));

        // REQ-22: only a manager edits the due date.
        object Dto(DateTime? due) => new
        {
            title = "Clavier cassé", requestedItem = "REQ-21 Clavier", dueDate = due, status = "Approved",
            ownerType = "Group", ownerId = "GRP-SUPPORT-REQ21", ownerDisplayName = "GRP-SUPPORT-REQ21"
        };
        var later = DateTime.UtcNow.Date.AddDays(10);
        Assert.Equal(HttpStatusCode.BadRequest, (await u.PutAsJsonAsync($"/api/requests/{Id(req)}", Dto(later))).StatusCode);
        Assert.Equal(later, (await Json(await m.PutAsJsonAsync($"/api/requests/{Id(req)}", Dto(later)))).GetProperty("dueDate").GetDateTime().Date);

        // With approval: no due date before approval, then approval + target time.
        var approval = await Json(await m.PostAsJsonAsync("/api/request-catalog", Item("REQ-22 Poste", true, hours: 48, group: "GRP-POSTES-REQ22")));
        var r2 = await Json(await u.PostAsJsonAsync("/api/requests", new { title = "Nouveau poste", catalogItemId = Id(approval) }));
        Assert.Equal(JsonValueKind.Null, r2.GetProperty("dueDate").ValueKind);
        var approved = await Json(await m.PutAsJsonAsync($"/api/requests/{Id(r2)}", new { title = "Nouveau poste", requestedItem = "REQ-22 Poste", status = "Approved" }));
        Assert.InRange(approved.GetProperty("dueDate").GetDateTime().ToUniversalTime(), DateTime.UtcNow.AddHours(47.9), DateTime.UtcNow.AddHours(48.1));
        Assert.Equal("GRP-POSTES-REQ22", approved.GetProperty("ownerId").GetString());
    }

    [Fact]
    public async Task REQ_22_due_date_sent_back_to_the_day_by_the_form()
    {
        // The record's form shows only the day of the due date and sends it back at midnight UTC.
        var m = api.Client("Manager", "req22j.manager");
        var u = api.Client("User", "req22j.user");
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", Item("REQ-22 Écran", false, hours: 24, group: "GRP-ECRANS-REQ22J")));
        var req = await Json(await u.PostAsJsonAsync("/api/requests", new { title = "Écran en panne", catalogItemId = Id(item) }));
        // Value read back from the database (PostgreSQL precision), to compare it with the next responses.
        var due = (await Json(await u.GetAsync($"/api/requests/{Id(req)}"))).GetProperty("dueDate").GetDateTime().ToUniversalTime();
        object Dto(string status) => new
        {
            title = "Écran en panne", requestedItem = "REQ-22 Écran", status,
            dueDate = DateTime.SpecifyKind(due.Date, DateTimeKind.Utc),
            ownerType = "Group", ownerId = "GRP-ECRANS-REQ22J", ownerDisplayName = "GRP-ECRANS-REQ22J"
        };

        // The fulfilment User takes on the request: same day, due date unchanged, time included.
        var taken = await Json(await u.PutAsJsonAsync($"/api/requests/{Id(req)}", Dto("In progress")));
        Assert.Equal("In progress", taken.GetProperty("status").GetString());
        Assert.Equal(due, taken.GetProperty("dueDate").GetDateTime().ToUniversalTime());
        // The manager who saves the record without touching the due date does not bring it back to midnight.
        var saved = await Json(await m.PutAsJsonAsync($"/api/requests/{Id(req)}", Dto("In progress")));
        Assert.Equal(due, saved.GetProperty("dueDate").GetDateTime().ToUniversalTime());
    }

    [Fact]
    public async Task REQ_22_without_a_target_time_the_wished_due_date_stays_free()
    {
        // Decision of 2026-10-29 (#204): only the computed due date of a template with a target time is reserved.
        var m = api.Client("Manager", "req22l.manager");
        var u = api.Client("User", "req22l.user");
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", Item("REQ-22 Badge", false)));
        var wished = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(5), DateTimeKind.Utc);
        var req = await Json(await u.PostAsJsonAsync("/api/requests", new { title = "Badge perdu", catalogItemId = Id(item), dueDate = wished }));
        Assert.Equal(wished, req.GetProperty("dueDate").GetDateTime().ToUniversalTime());

        var later = wished.AddDays(3);
        var changed = await Json(await u.PutAsJsonAsync($"/api/requests/{Id(req)}", new
        {
            title = "Badge perdu", requestedItem = "REQ-22 Badge",
            status = req.GetProperty("status").GetString(), dueDate = later
        }));
        Assert.Equal(later, changed.GetProperty("dueDate").GetDateTime().ToUniversalTime());
    }

    [Fact]
    public async Task REQ_30_overdue_request_flagged()
    {
        var m = api.Client("Manager", "req30.manager");
        var req = await Json(await m.PostAsJsonAsync("/api/requests", new
        {
            title = "REQ-30", requestedItem = "Badge", ownerType = "User", ownerId = "req30.tech", ownerDisplayName = "Tech"
        }));
        await using (var db = api.Database())
        {
            var r = await db.ServiceRequests.FirstAsync(x => x.Id == Id(req));
            r.DueDate = DateTime.UtcNow.Date.AddDays(-1);
            await db.SaveChangesAsync();
        }
        Assert.True((await Json(await m.GetAsync($"/api/requests/{Id(req)}"))).GetProperty("overdue").GetBoolean());
        var console = await Json(await m.GetAsync("/api/console"));
        Assert.Contains(console.GetProperty("management").GetProperty("overdueRequests").EnumerateArray(), r => Id(r) == Id(req));

        await Json(await api.Client().PostAsync("/api/notifications/run", null));
        await Json(await api.Client().PostAsync("/api/notifications/run", null));
        var events = (await Json(await api.Client("User", "req30.tech").GetAsync("/api/notifications"))).GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("reference").GetString() == req.GetProperty("reference").GetString())
            .Select(n => n.GetProperty("event").GetString()!).ToList();
        Assert.Single(events, e => e.StartsWith("Overdue request"));
    }
}
