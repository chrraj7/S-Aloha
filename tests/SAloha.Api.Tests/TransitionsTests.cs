using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Constrained transitions (SOC-05): only those of the § 4 table of each practice.</summary>
[Collection("api")]
public class TransitionsTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Refused(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == HttpStatusCode.BadRequest, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private static object Incident(string? status = null) => new
    {
        title = "Transition", impact = "Medium", urgency = "Medium", status, resolution = "Fixed",
        resolutionCode = "Fix applied", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
    };

    [Fact]
    public async Task An_unlisted_transition_is_refused_with_the_reachable_statuses()
    {
        var c = api.Client("Manager");
        var i = await Json(await c.PostAsJsonAsync("/api/incidents", Incident()));
        var message = await Refused(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("On hold")));
        Assert.Equal("Transition from “New” to “On hold” not allowed. From “New”: “In progress”, “Resolved”.", message);
    }

    [Fact]
    public async Task A_final_status_has_no_more_transitions()
    {
        var c = api.Client("Manager");
        var i = await Json(await c.PostAsJsonAsync("/api/incidents", Incident()));
        foreach (var status in new[] { "Resolved", "Closed" })
            await Json(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident(status)));
        var message = await Refused(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("In progress")));
        Assert.Contains("“Closed” is a final status", message);
    }

    [Fact]
    public async Task The_manager_is_also_bound_by_the_transitions()
    {
        // Requested → Authorised skips the assessment (CHG-11): refused even to a Manager.
        var m = api.Client("Manager");
        var dto = new
        {
            title = "Sans évaluation", changeType = "Normal", risk = "Medium", status = (string?)null,
            implementationPlan = "p", backoutPlan = "b"
        };
        var c = await Json(await m.PostAsJsonAsync("/api/changes", dto));
        await Refused(await m.PutAsJsonAsync($"/api/changes/{Id(c)}", dto with { status = "Authorised" }));
        await ChangeTestData.LinkCiAsync(m, Id(c));   // CHG-16
        await Json(await m.PutAsJsonAsync($"/api/changes/{Id(c)}", dto with { status = "Assessed" }));
        // CHG-21: a manager other than the requester authorises.
        await Json(await api.Client("Manager", "chef.transitions").PutAsJsonAsync($"/api/changes/{Id(c)}", dto with { status = "Authorised" }));
    }

    [Fact]
    public async Task A_published_article_is_not_unpublished_by_hand_but_archived()
    {
        var m = api.Client("Manager");
        object Dto(string? status) => new { title = "Dépublier", articleType = "FAQ", content = "c", status };
        var a = await Json(await api.Client("User", "redacteur.transitions").PostAsJsonAsync("/api/knowledge", Dto(null)));   // KB-16
        await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Dto("Published")));
        await Refused(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Dto("Draft")));
        await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Dto("Archived")));
        await Json(await m.PutAsJsonAsync($"/api/knowledge/{Id(a)}", Dto("Draft")));
    }

    [Fact]
    public async Task Problem_resolved_only_after_analysis_and_reopenable_once_closed()
    {
        var m = api.Client("Manager");
        object Dto(string? status) => new
        {
            title = "Transitions PRB", description = "d", status, impact = "Medium", urgency = "Medium",
            category = "c", affectedService = "s", knownErrorWorkaround = (string?)null, rootCause = "Cause établie",
            closureCode = "Fixed", reopenReason = "Réouverture motivée (PRB-10)", source = "Proactive"
        };
        var p = await Json(await m.PostAsJsonAsync("/api/problems", Dto(null)));
        await Refused(await m.PutAsJsonAsync($"/api/problems/{Id(p)}", Dto("Resolved")));
        foreach (var status in new[] { "Under analysis", "Resolved", "Closed", "Under analysis" })
            await Json(await m.PutAsJsonAsync($"/api/problems/{Id(p)}", Dto(status)));
    }

    [Theory]
    [InlineData("/api/incidents", "Closed")]
    [InlineData("/api/requests", "Closed")]
    [InlineData("/api/changes", "Closed")]
    [InlineData("/api/configuration-items", "Retired")]
    [InlineData("/api/services", "Retired")]
    [InlineData("/api/agreements", "Expired")]
    [InlineData("/api/improvements", "Completed")]
    [InlineData("/api/problems", null)]
    public async Task Each_practice_exposes_its_transition_graph(string path, string? final)
    {
        var graph = await Json(await api.Client("User").GetAsync($"{path}/transitions"));
        Assert.True(graph.EnumerateObject().Count() >= 3);
        if (final is not null) Assert.Empty(graph.GetProperty(final).EnumerateArray());
    }
}
