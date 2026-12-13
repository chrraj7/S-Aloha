using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>Reporting dashboard (REP-xx) and the incident indicators that feed it (INC-21, INC-23, INC-27).</summary>
[Collection("api")]
public class DashboardTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }
    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    // Service specific to the test: the database is shared, the service filter isolates the counts.
    private readonly string _svc = $"Paie {Guid.NewGuid():N}"[..14];

    private object Incident(string title, string? status = null, bool major = false, DateTime? occurredAt = null) => new
    {
        title, description = "d", status, impact = "High", urgency = "Medium", category = "Network",
        affectedService = _svc, isMajor = major, occurredAt,
        resolution = status is "Resolved" ? "Redémarrage" : null, resolutionCode = status is "Resolved" ? "Fix applied" : null,
        ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
    };

    private async Task ServiceWithSla(HttpClient m)
    {
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = _svc, criticality = "High", status = "In service",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        object Sla(string? status) => new
        {
            title = "SLA paie", serviceId = Id(svc), customer = "RH", status, validFrom = DateTime.UtcNow.Date.AddDays(-1),
            resolutionHoursP1 = 4, resolutionHoursP2 = 8, resolutionHoursP3 = 24, resolutionHoursP4 = 72
        };
        var sla = await Json(await m.PostAsJsonAsync("/api/agreements", Sla(null)));
        await Json(await m.PutAsJsonAsync($"/api/agreements/{Id(sla)}", Sla("Active")));
    }

    [Fact]
    public async Task INC_21_resolution_due_date_taken_from_the_service_SLA()
    {
        var m = api.Client("Manager");
        await ServiceWithSla(m);
        var inc = await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Paie lente")));
        var hours = new Dictionary<string, int> { ["P1"] = 4, ["P2"] = 8, ["P3"] = 24, ["P4"] = 72 }[inc.GetProperty("priority").GetString()!];
        var due = inc.GetProperty("resolutionDueAt").GetDateTime() - inc.GetProperty("createdAt").GetDateTime();
        Assert.Equal(hours, due.TotalHours, 3);

        // Without an SLA for the service: no due date.
        var other = await Json(await m.PostAsJsonAsync("/api/incidents", new
        {
            title = "Hors SLA", impact = "Low", urgency = "Low", affectedService = "Service sans SLA", isMajor = false
        }));
        Assert.Equal(JsonValueKind.Null, other.GetProperty("resolutionDueAt").ValueKind);
    }

    [Fact]
    public async Task INC_27_observed_start_never_after_the_report()
    {
        var res = await api.Client("User").PostAsJsonAsync("/api/incidents", Incident("Futur", occurredAt: DateTime.UtcNow.AddHours(2)));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("observed start", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task REP_10_to_15_incidents_tab_MTTD_FCR_backlog_and_follow_up()
    {
        var m = api.Client("Manager");
        await ServiceWithSla(m);
        // Resolved straight away: first contact (INC-23), detected 2 h after the start (INC-27).
        var occurred = DateTime.UtcNow.AddHours(-2);
        var first = await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Premier contact", occurredAt: occurred)));
        var fcr = await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(first)}", Incident("Premier contact", "Resolved", occurredAt: occurred)));
        Assert.True(fcr.GetProperty("firstContactResolution").GetBoolean());
        // Taken on then resolved: not at first contact.
        var second = await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Escaladé")));
        await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(second)}", Incident("Escaladé", "In progress")));
        var resolved = await Json(await m.PutAsJsonAsync($"/api/incidents/{Id(second)}", Incident("Escaladé", "Resolved")));
        Assert.False(resolved.GetProperty("firstContactResolution").GetBoolean());
        // Open major one: to follow.
        await Json(await m.PostAsJsonAsync("/api/incidents", Incident("Paie arrêtée", major: true)));

        var tab = await Json(await api.Client("User").GetAsync($"/api/reports/dashboard/incidents?service={Uri.EscapeDataString(_svc)}"));
        var k = tab.GetProperty("kpis");
        Assert.Equal(2, k.GetProperty("resolved").GetInt32());
        Assert.Equal(50, k.GetProperty("fcr").GetDouble());
        Assert.Equal(2, k.GetProperty("mttdHours").GetDouble(), 1);
        Assert.Equal(1, k.GetProperty("open").GetInt32());
        Assert.Equal(1, tab.GetProperty("backlog")[0].GetProperty("count").GetInt32());
        var burnUp = tab.GetProperty("burnUp").EnumerateArray().Last();
        Assert.Equal(3, burnUp.GetProperty("created").GetInt32());
        Assert.Equal(2, burnUp.GetProperty("resolved").GetInt32());
        var watch = Assert.Single(tab.GetProperty("watch").EnumerateArray());
        Assert.True(watch.GetProperty("isMajor").GetBoolean());

        // Summary: the open major one weighs on the score and alerts the Incidents tab.
        var overview = await Json(await m.GetAsync($"/api/reports/dashboard/overview?service={Uri.EscapeDataString(_svc)}"));
        Assert.Equal(1, overview.GetProperty("kpis").GetProperty("majorIncidentsOpen").GetInt32());
        Assert.Equal(100, overview.GetProperty("kpis").GetProperty("slaRate").GetDouble());
        // The projects, without a service, count whatever the filter: we check the penalty and the sum.
        var health = overview.GetProperty("health");
        var factors = health.GetProperty("factors").EnumerateArray().ToList();
        Assert.Equal(25, factors.Single(f => f.GetProperty("label").GetString() == "Open major incidents").GetProperty("penalty").GetInt32());
        Assert.Equal(100 - factors.Sum(f => f.GetProperty("penalty").GetInt32()), health.GetProperty("score").GetInt32());
        Assert.Equal("bad", overview.GetProperty("badges").GetProperty("incidents").GetProperty("tone").GetString());
        Assert.Equal(30, overview.GetProperty("volume").GetArrayLength());
        var critical = overview.GetProperty("priorityMatrix")[0];
        Assert.Equal("Critical", critical.GetProperty("level").GetString());
        Assert.Equal(1, critical.GetProperty("incidents").GetInt32());
    }

    [Fact]
    public async Task REP_20_to_25_problems_tab_funnel()
    {
        var m = api.Client("Manager");
        await Json(await m.PostAsJsonAsync("/api/problems", new
        {
            title = "Lenteurs récurrentes", description = "d", impact = "Medium", urgency = "Medium", category = "Network", affectedService = _svc
        }));
        var tab = await Json(await m.GetAsync($"/api/reports/dashboard/problems?service={Uri.EscapeDataString(_svc)}"));
        Assert.Equal(1, tab.GetProperty("kpis").GetProperty("open").GetInt32());
        var funnel = tab.GetProperty("funnel");
        Assert.Equal("Identified", funnel[0].GetProperty("stage").GetString());
        Assert.Equal(1, funnel[0].GetProperty("count").GetInt32());
        Assert.Equal(_svc, tab.GetProperty("topServices")[0].GetProperty("label").GetString());
    }

    [Fact]
    public async Task REP_32_project_tolerances_serialised()
    {
        var m = api.Client("Manager");
        // Project late beyond its schedule tolerance.
        object Dto(string? status) => new
        {
            title = $"Retard {_svc}", description = "", status, method = "Scrum", justification = "ROI",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto",
            startDate = DateTime.UtcNow.Date.AddDays(-60), targetEndDate = DateTime.UtcNow.Date.AddDays(-10), toleranceDays = 2
        };
        var p = await Json(await m.PostAsJsonAsync("/api/projects", Dto(null)));
        await Json(await m.PutAsJsonAsync($"/api/projects/{Id(p)}", Dto("In progress")));

        var tab = await Json(await m.GetAsync("/api/reports/dashboard/changes-projects"));
        var row = tab.GetProperty("projects").EnumerateArray().Single(x => Id(x) == Id(p));
        Assert.Equal("Out of tolerance", row.GetProperty("tolerance").GetProperty("time").GetString());
        Assert.Equal("Not applicable", row.GetProperty("tolerance").GetProperty("cost").GetString());
    }

    [Fact]
    public async Task REQ_41_an_entered_due_date_holds_until_the_end_of_its_day()
    {
        // #528: fulfilled on the day of its entered due date, a request is on time; the next day, overdue.
        var m = api.Client("Manager", "chef.req41");
        var name = $"Prêt {Guid.NewGuid():N}"[..14];
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = name, criticality = "Medium", status = "In service", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", new
        {
            name = $"Prêt {name}", description = "d", serviceId = Id(svc), requiresApproval = false, fulfillmentGroup = "GRP-ACCUEIL"
        }));
        object R(string? status) => new
        {
            title = "Prêt", requestedItem = "", catalogItemId = Id(item), status,
            ownerType = "Group", ownerId = "GRP-ACCUEIL", ownerDisplayName = "GRP-ACCUEIL"
        };
        var ids = new List<int>();
        for (var i = 0; i < 2; i++)
        {
            var id = Id(await Json(await m.PostAsJsonAsync("/api/requests", R(null))));
            foreach (var st in new[] { "In progress", "Fulfilled" })
            {
                var cur = (await Json(await m.GetAsync($"/api/requests/{id}"))).GetProperty("status").GetString();
                if (cur != st && !(st == "In progress" && cur == "Fulfilled")) await Json(await m.PutAsJsonAsync($"/api/requests/{id}", R(st)));
            }
            ids.Add(id);
        }
        var zone = TimeZoneInfo.FindSystemTimeZoneById((await Json(await m.GetAsync("/api/organisation"))).GetProperty("timeZone").GetString()!);
        await using (var db = api.Database())
        {
            var same = await db.ServiceRequests.SingleAsync(x => x.Id == ids[0]);
            var next = await db.ServiceRequests.SingleAsync(x => x.Id == ids[1]);
            var day = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(same.FulfilledAt!.Value, zone).Date, DateTimeKind.Utc);
            same.DueDate = day;                 // due on the day of fulfilment
            next.DueDate = day.AddDays(-1);     // due the day before
            await db.SaveChangesAsync();
        }
        var k = (await Json(await m.GetAsync($"/api/reports/dashboard/requests?service={Uri.EscapeDataString(name)}"))).GetProperty("kpis");
        Assert.Equal(2, k.GetProperty("dated").GetInt32());
        Assert.Equal(50, k.GetProperty("onTime").GetDouble());
    }

    [Fact]
    public async Task REP_60_to_63_requests_tab_time_compliance_approval_satisfaction()
    {
        var m = api.Client("Manager", "chef.rep60");
        var svc = await Json(await m.PostAsJsonAsync("/api/services", new
        {
            title = _svc, criticality = "Medium", status = "In service",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        }));
        var item = await Json(await m.PostAsJsonAsync("/api/request-catalog", new
        {
            name = $"Badge {_svc}", description = "d", serviceId = Id(svc), requiresApproval = true, targetHours = 1000, fulfillmentGroup = "GRP-ACCUEIL"
        }));
        var requester = api.Client("User", "demandeur.rep60");
        object R(string? status, string? reason = null, DateTime? due = null) => new
        {
            title = "Badge", requestedItem = "", catalogItemId = Id(item), status, rejectionReason = reason, dueDate = due,
            ownerType = "Group", ownerId = "GRP-ACCUEIL", ownerDisplayName = "GRP-ACCUEIL"
        };   // REQ-13: owner sent back with the record
        async Task<int> Create() => Id(await Json(await requester.PostAsJsonAsync("/api/requests", R(null))));
        // An update sends back the due date computed on approval (REQ-22).
        async Task Move(HttpClient c, int id, string status)
        {
            var due = (await Json(await c.GetAsync($"/api/requests/{id}"))).GetProperty("dueDate");
            await Json(await c.PutAsJsonAsync($"/api/requests/{id}", R(status, due: due.ValueKind == JsonValueKind.Null ? null : due.GetDateTime())));
        }

        var done = await Create();
        foreach (var st in new[] { "Approved", "In progress", "Fulfilled" }) await Move(m, done, st);
        await Move(requester, done, "Closed");
        await Json(await requester.PostAsJsonAsync($"/api/requests/{done}/satisfaction", new { score = 4 }));
        var rejected = await Create();
        await Json(await m.PutAsJsonAsync($"/api/requests/{rejected}", R("Rejected", "Hors politique")));
        var late = await Create();
        await Move(m, late, "Approved");
        await using (var db = api.Database())
        {
            var e = await db.ServiceRequests.SingleAsync(x => x.Id == late);
            e.DueDate = DateTime.UtcNow.AddDays(-3);
            await db.SaveChangesAsync();
        }

        var tab = await Json(await m.GetAsync($"/api/reports/dashboard/requests?service={Uri.EscapeDataString(_svc)}"));
        var k = tab.GetProperty("kpis");
        Assert.Equal(1, k.GetProperty("fulfilled").GetInt32());
        Assert.Equal(100, k.GetProperty("onTime").GetDouble());
        Assert.Equal(66.7, k.GetProperty("approvalRate").GetDouble());
        Assert.Equal(4, k.GetProperty("satisfaction").GetDouble());
        Assert.Equal((1, 1), (k.GetProperty("open").GetInt32(), k.GetProperty("overdue").GetInt32()));
        var row = Assert.Single(tab.GetProperty("byItem").EnumerateArray());
        Assert.Equal((3, 66.7), (row.GetProperty("created").GetInt32(), row.GetProperty("approvalRate").GetDouble()));
        Assert.Equal(1, tab.GetProperty("scores")[3].GetProperty("count").GetInt32());
        Assert.Equal(late, Id(Assert.Single(tab.GetProperty("watch").EnumerateArray())));
        var overview = await Json(await m.GetAsync($"/api/reports/dashboard/overview?service={Uri.EscapeDataString(_svc)}"));
        Assert.Equal(1, overview.GetProperty("badges").GetProperty("requests").GetProperty("count").GetInt32());
    }

    [Theory]
    [InlineData("changes-projects", "kpis")]
    [InlineData("compliance", "knowledge")]
    [InlineData("requests", "scores")]
    public async Task Tabs_accessible_to_any_user(string tab, string key)
    {
        var body = await Json(await api.Client("User").GetAsync($"/api/reports/dashboard/{tab}?from=2026-01-01&to=2026-12-31"));
        Assert.True(body.TryGetProperty(key, out _));
    }
}
