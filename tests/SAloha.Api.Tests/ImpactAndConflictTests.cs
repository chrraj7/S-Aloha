using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Impact view of a CI (#30) and conflicts of the change schedule (#29).</summary>
[Collection("api-cmdb")]
public class ImpactAndConflictTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    private static async Task<JsonElement> Ci(HttpClient c, string name) =>
        await Json(await c.PostAsJsonAsync("/api/configuration-items",
            new { title = name, ciType = "Server", environment = "Production", ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto" }));

    private static async Task Relate(HttpClient c, JsonElement source, JsonElement target, string type) =>
        await Json(await c.PostAsJsonAsync($"/api/configuration-items/{Id(source)}/relations",
            new { targetReference = Ref(target), type }));

    private static string[] Refs(JsonElement impact, string side) =>
        impact.GetProperty(side).EnumerateArray().Select(Ref).ToArray();

    [Fact]
    public async Task Transitive_impact_according_to_the_direction_of_each_relationship()
    {
        var c = api.Client();
        var appli = await Ci(c, "impact-appli");
        var bdd = await Ci(c, "impact-bdd");
        var hote = await Ci(c, "impact-hote");
        var baie = await Ci(c, "impact-baie");
        await Relate(c, appli, bdd, "Depends on");     // the failure of bdd affects appli
        await Relate(c, hote, bdd, "Hosts");        // the failure of hote affects bdd
        await Relate(c, hote, baie, "Depends on");     // the failure of baie affects hote

        var fromBaie = await Json(await c.GetAsync($"/api/configuration-items/{Id(baie)}/impact"));
        Assert.Equal(new[] { Ref(hote), Ref(bdd), Ref(appli) }, Refs(fromBaie, "downstream"));
        Assert.Empty(Refs(fromBaie, "upstream"));
        var appliEntry = fromBaie.GetProperty("downstream").EnumerateArray().Last();
        Assert.Equal(3, appliEntry.GetProperty("depth").GetInt32());
        Assert.Equal(Ref(bdd), Ref(appliEntry.GetProperty("via")));

        var fromAppli = await Json(await c.GetAsync($"/api/configuration-items/{Id(appli)}/impact"));
        Assert.Empty(Refs(fromAppli, "downstream"));
        Assert.Equal(new[] { Ref(bdd), Ref(hote), Ref(baie) }, Refs(fromAppli, "upstream"));
    }

    [Fact]
    public async Task Impact_ends_on_a_cycle_and_cites_each_CI_only_once()
    {
        var c = api.Client();
        var a = await Ci(c, "cycle-a");
        var b = await Ci(c, "cycle-b");
        var d = await Ci(c, "cycle-c");
        await Relate(c, a, b, "Connects to");
        await Relate(c, b, d, "Connects to");
        await Relate(c, d, a, "Connects to");

        var impact = await Json(await c.GetAsync($"/api/configuration-items/{Id(a)}/impact"));
        var down = Refs(impact, "downstream");
        Assert.Equal(new[] { Ref(d), Ref(b) }, down);    // a itself does not appear
        Assert.Equal(down.Length, down.Distinct().Count());
        Assert.Equal(new[] { Ref(b), Ref(d) }, Refs(impact, "upstream"));
    }

    [Fact]
    public async Task Impact_of_an_unknown_CI_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client().GetAsync("/api/configuration-items/999999/impact")).StatusCode);
    }

    private static readonly DateTime Day = DateTime.UtcNow.Date.AddDays(30);

    private async Task<JsonElement> Change(HttpClient c, string title, int startHour, int? endHour, JsonElement ci,
        string type = "Standard")
    {
        int? model = type == "Standard" ? await ChangeTestData.StandardModelIdAsync(api) : null;   // CHG-26
        var chg = await Json(await c.PostAsJsonAsync("/api/changes", new
        {
            title, changeType = type, standardModelId = model, risk = "Low", implementationPlan = "p", backoutPlan = "b",
            plannedStart = Day.AddHours(startHour), plannedEnd = endHour is null ? (DateTime?)null : Day.AddHours(endHour.Value)
        }));
        await Json(await c.PostAsJsonAsync("/api/links", new { fromType = "change", fromId = Id(chg), toReference = Ref(ci) }));
        return chg;
    }

    private static async Task<string[]> ConflictsOf(HttpClient c, JsonElement change) =>
        (await Json(await c.GetAsync($"/api/changes/{Id(change)}/conflicts")))
        .EnumerateArray().Select(x => x.GetProperty("changeReference").GetString()!).ToArray();

    [Fact]
    public async Task Conflict_when_two_changes_affect_the_same_CI_on_overlapping_slots()
    {
        var c = api.Client();
        var srv = await Ci(c, "conflit-srv");
        var autre = await Ci(c, "conflit-autre");
        var a = await Change(c, "Conflit A", 20, 22, srv);
        var b = await Change(c, "Conflit B", 21, 23, srv);          // overlaps A on srv
        var apres = await Change(c, "Conflit après", 22, 23, srv);  // starts when A ends: overlaps B only
        var ailleurs = await Change(c, "Conflit ailleurs", 20, 22, autre);
        var sansFin = await Change(c, "Conflit sans fin", 22, null, autre); // one hour by default: 22:00–23:00

        Assert.Equal(new[] { Ref(b) }, await ConflictsOf(c, a));
        Assert.Equal(new[] { Ref(a), Ref(apres) }, (await ConflictsOf(c, b)).OrderBy(r => r).ToArray());
        Assert.Empty(await ConflictsOf(c, ailleurs));
        Assert.Empty(await ConflictsOf(c, sansFin));

        var schedule = await Json(await c.GetAsync("/api/changes/schedule"));
        var rowA = schedule.EnumerateArray().Single(x => Id(x) == Id(a));
        var conflict = rowA.GetProperty("conflicts").EnumerateArray().Single();
        Assert.Equal(Ref(srv), conflict.GetProperty("ciReference").GetString());
        Assert.Equal(Ref(b), conflict.GetProperty("changeReference").GetString());
    }

    [Fact]
    public async Task A_rejected_change_is_no_longer_in_conflict()
    {
        var c = api.Client();
        var srv = await Ci(c, "rejet-srv");
        var a = await Change(c, "Rejet A", 10, 12, srv);
        var b = await Change(c, "Rejet B", 11, 13, srv, "Normal");
        Assert.Single(await ConflictsOf(c, a));

        // A change is rejected after assessment (CHG-11).
        foreach (var status in new[] { "Assessed", "Rejected" })
            await Json(await c.PutAsJsonAsync($"/api/changes/{Id(b)}", new
            {
                title = "Rejet B", changeType = "Normal", risk = "Low", status, implementationPlan = "p", backoutPlan = "b",
                rejectionReason = "Créneau occupé",
                plannedStart = Day.AddHours(11), plannedEnd = Day.AddHours(13)
            }));
        Assert.Empty(await ConflictsOf(c, a));
    }
}
