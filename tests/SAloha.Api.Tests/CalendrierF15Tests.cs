using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>
/// F15 work, step 5g (page content audit, findings 32 and 33): the change schedule
/// reads by window (`from`, `to` excluded) to navigate from week to week; the freeze
/// periods of the window read the same way. Without `to`, nothing changes.
/// </summary>
[Collection("api")]
public class CalendrierF15Tests(ApiFixture api) : IAsyncLifetime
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

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Day(DateTime d) => d.ToString("yyyy-MM-dd");

    [Fact]
    public async Task F15_the_schedule_and_the_freezes_are_read_by_window()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var m = api.Client("Manager", $"chef.{tag}");
        // Far in the future, a separate week per test run (no other test schedules there).
        var monday = new DateTime(2031, 1, 6, 0, 0, 0, DateTimeKind.Utc).AddDays(7 * Random.Shared.Next(0, 40));
        async Task<int> Change(DateTime start) => Id(await Json(await m.PostAsJsonAsync("/api/changes", new
        {
            title = $"Bascule {tag} {start:dd/MM}", changeType = "Normal", risk = "Low", plannedStart = start, plannedEnd = start.AddHours(2),
        })));
        var before = await Change(monday.AddDays(-3).AddHours(9));
        var inside = await Change(monday.AddDays(2).AddHours(9));
        var after = await Change(monday.AddDays(9).AddHours(9));

        var week = (await Json(await m.GetAsync($"/api/changes/schedule?from={Day(monday)}&to={Day(monday.AddDays(7))}")))
            .EnumerateArray().Select(Id).ToList();
        Assert.Contains(inside, week);
        Assert.DoesNotContain(before, week);
        Assert.DoesNotContain(after, week);
        // Without `to`: everything after `from`, as before.
        var open = (await Json(await m.GetAsync($"/api/changes/schedule?from={Day(monday)}"))).EnumerateArray().Select(Id).ToList();
        Assert.Contains(after, open);

        var freeze = await Json(await m.PostAsJsonAsync("/api/change-freezes", new { start = monday.AddDays(14), end = monday.AddDays(16), reason = $"Gel {tag}" }));
        try
        {
            var none = (await Json(await m.GetAsync($"/api/change-freezes?from={Day(monday)}&to={Day(monday.AddDays(7))}"))).EnumerateArray();
            Assert.DoesNotContain(none, f => Id(f) == Id(freeze));
            var later = (await Json(await m.GetAsync($"/api/change-freezes?from={Day(monday.AddDays(7))}&to={Day(monday.AddDays(21))}"))).EnumerateArray();
            Assert.Contains(later, f => Id(f) == Id(freeze));
        }
        finally { await m.DeleteAsync($"/api/change-freezes/{Id(freeze)}"); }
    }
}
