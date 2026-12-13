using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>
/// F15 work, step 3a (page content audit, finding 12): a register reads by
/// pages, with its total in the <c>X-Total-Count</c> header; without <c>page</c>, the response stays
/// whole (MCP server, mobile application). Predefined incident views: major ones, SLA at
/// risk or breached.
/// </summary>
[Collection("api")]
public class RegistreF15Tests(ApiFixture api) : IAsyncLifetime
{
    // Starting the API applies the migrations: run alone, this test arrives before them.
    public async Task InitializeAsync() => await api.Client().GetAsync("/health/live");

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private async Task<int> Incident(string title)
    {
        var e = await Json(await api.Client().PostAsJsonAsync("/api/incidents", new
        {
            title, description = "Signalé par la supervision", impact = "Medium", urgency = "Medium",
        }));
        return e.GetProperty("id").GetInt32();
    }

    private static List<int> Ids(JsonElement list) => list.EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToList();

    [Fact]
    public async Task F15_a_register_reads_by_pages_with_its_total_and_stays_whole_without_a_page()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var ids = new List<int>();
        for (var i = 1; i <= 7; i++) ids.Add(await Incident($"Imprimante {i} {tag}"));

        var first = await api.Client().GetAsync($"/api/incidents?q={tag}&page=1&size=5");
        var page1 = await Json(first);
        Assert.Equal("7", Assert.Single(first.Headers.GetValues("X-Total-Count")));
        Assert.Equal(5, page1.GetArrayLength());
        // From the most recent to the oldest: the first page starts with the last one created.
        Assert.Equal(ids[6], Ids(page1)[0]);

        var second = await api.Client().GetAsync($"/api/incidents?q={tag}&page=2&size=5");
        var page2 = await Json(second);
        Assert.Equal("7", Assert.Single(second.Headers.GetValues("X-Total-Count")));
        Assert.Equal([ids[1], ids[0]], Ids(page2));

        // Without `page`: everything, without a header (compatibility of the clients that read the whole list).
        var whole = await api.Client().GetAsync($"/api/incidents?q={tag}");
        Assert.Equal(7, (await Json(whole)).GetArrayLength());
        Assert.False(whole.Headers.Contains("X-Total-Count"));

        // A size out of bounds is brought back between 1 and 200.
        var tiny = await Json(await api.Client().GetAsync($"/api/incidents?q={tag}&page=1&size=0"));
        Assert.Equal(1, tiny.GetArrayLength());
    }

    /// <summary>
    /// Design audit, A25: the register sorts by <c>sort</c> (reference, status in lifecycle
    /// order, priority for incidents); <c>-</c> reverses; an unknown key keeps the default
    /// order, from the most recent to the oldest.
    /// </summary>
    [Fact]
    public async Task A25_a_register_sorts_by_reference_status_and_priority()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var a = await Incident($"Poste lent {tag}");
        var b = await Incident($"Wifi instable {tag}");
        var c = await Incident($"Badge refusé {tag}");
        await using (var db = api.Database())
        {
            // b goes in progress with the highest priority; c is closed, lowest priority.
            await db.Incidents.Where(i => i.Id == b).ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, "In progress").SetProperty(i => i.Priority, "P1"));
            await db.Incidents.Where(i => i.Id == c).ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, "Closed").SetProperty(i => i.Priority, "P4"));
            await db.Incidents.Where(i => i.Id == a).ExecuteUpdateAsync(u => u.SetProperty(i => i.Priority, "P2"));
        }
        async Task<List<int>> Sorted(string sort) => Ids(await Json(await api.Client().GetAsync($"/api/incidents?q={tag}&page=1&size=10&sort={sort}")));

        Assert.Equal([a, b, c], await Sorted("reference"));
        Assert.Equal([c, b, a], await Sorted("-reference"));
        // Lifecycle order (New, In progress, …, Closed), not alphabetical ("Closed" would come first).
        Assert.Equal([a, b, c], await Sorted("status"));
        Assert.Equal([c, b, a], await Sorted("-status"));
        Assert.Equal([b, a, c], await Sorted("priority"));
        Assert.Equal([c, a, b], await Sorted("-priority"));
        // Unknown key: the default order, from the most recent to the oldest.
        Assert.Equal([c, b, a], await Sorted("inconnu"));
        // Without `page`, the sort applies to the whole list too.
        Assert.Equal([b, a, c], Ids(await Json(await api.Client().GetAsync($"/api/incidents?q={tag}&sort=priority"))));
    }

    /// <summary>A25: by due date, a request without a due date comes after the others, in both directions.</summary>
    [Fact]
    public async Task A25_requests_sort_by_due_date_those_without_a_due_date_last()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        async Task<int> Request(string title) => (await Json(await api.Client().PostAsJsonAsync("/api/requests", new
        {
            title, description = "Pour le nouvel arrivant", requestedItem = "Workstation",
        }))).GetProperty("id").GetInt32();
        var soon = await Request($"Écran {tag}");
        var later = await Request($"Clavier {tag}");
        var none = await Request($"Souris {tag}");
        await using (var db = api.Database())
        {
            await db.ServiceRequests.Where(r => r.Id == soon).ExecuteUpdateAsync(u => u.SetProperty(r => r.DueDate, new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc)));
            await db.ServiceRequests.Where(r => r.Id == later).ExecuteUpdateAsync(u => u.SetProperty(r => r.DueDate, new DateTime(2027, 3, 10, 0, 0, 0, DateTimeKind.Utc)));
            await db.ServiceRequests.Where(r => r.Id == none).ExecuteUpdateAsync(u => u.SetProperty(r => r.DueDate, (DateTime?)null));
        }
        async Task<List<int>> Sorted(string sort) => Ids(await Json(await api.Client().GetAsync($"/api/requests?q={tag}&page=1&size=10&sort={sort}")));

        Assert.Equal([soon, later, none], await Sorted("dueDate"));
        Assert.Equal([later, soon, none], await Sorted("-dueDate"));
    }

    [Fact]
    public async Task F15_views_of_major_incidents_and_sla_at_risk_paginated()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var major = await Incident($"Messagerie coupée {tag}");
        var breached = await Incident($"VPN lent {tag}");
        var calm = await Incident($"Écran noir {tag}");
        await using (var db = api.Database())
        {
            await db.Incidents.Where(i => i.Id == major).ExecuteUpdateAsync(u => u.SetProperty(i => i.IsMajor, true));
            var due = DateTime.UtcNow.AddHours(-1);
            await db.Incidents.Where(i => i.Id == breached)
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, "In progress").SetProperty(i => i.ResolutionDueAt, due));
            await db.Incidents.Where(i => i.Id == calm)
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.ResolutionDueAt, DateTime.UtcNow.AddDays(10)));
        }

        Assert.Equal([major], Ids(await Json(await api.Client().GetAsync($"/api/incidents?q={tag}&major=1"))));

        // Computed filter (SLA state): applied before the page, the total counts only the incidents kept.
        var risk = await api.Client().GetAsync($"/api/incidents?q={tag}&sla=at-risk&page=1&size=25");
        Assert.Equal([breached], Ids(await Json(risk)));
        Assert.Equal("1", Assert.Single(risk.Headers.GetValues("X-Total-Count")));

        // Without a view: all three.
        Assert.Equal(3, (await Json(await api.Client().GetAsync($"/api/incidents?q={tag}"))).GetArrayLength());
    }
}
