using System.Net.Http.Json;
using System.Text.Json;

namespace Tafarina.Api.Tests;

/// <summary>
/// Chantier F15, étape 5g (audit du contenu des pages, constats 32 et 33) : le calendrier des
/// changements se lit par fenêtre (`from`, `to` exclu) pour naviguer de semaine en semaine ; les
/// périodes de gel de la fenêtre se lisent de même. Sans `to`, rien ne change.
/// </summary>
[Collection("api")]
public class CalendrierF15Tests(ApiFixture api) : IAsyncLifetime
{
    // Le démarrage de l'API applique les migrations : lancé seul, ce test arrive avant elles.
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
    public async Task F15_le_calendrier_et_les_gels_se_lisent_par_fenetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var m = api.Client("Manager", $"chef.{tag}");
        // Loin dans l'avenir, une semaine à part par jeu de test (aucun autre test n'y planifie).
        var monday = new DateTime(2031, 1, 6, 0, 0, 0, DateTimeKind.Utc).AddDays(7 * Random.Shared.Next(0, 40));
        async Task<int> Change(DateTime start) => Id(await Json(await m.PostAsJsonAsync("/api/changes", new
        {
            title = $"Bascule {tag} {start:dd/MM}", changeType = "Normal", risk = "Faible", plannedStart = start, plannedEnd = start.AddHours(2),
        })));
        var before = await Change(monday.AddDays(-3).AddHours(9));
        var inside = await Change(monday.AddDays(2).AddHours(9));
        var after = await Change(monday.AddDays(9).AddHours(9));

        var week = (await Json(await m.GetAsync($"/api/changes/schedule?from={Day(monday)}&to={Day(monday.AddDays(7))}")))
            .EnumerateArray().Select(Id).ToList();
        Assert.Contains(inside, week);
        Assert.DoesNotContain(before, week);
        Assert.DoesNotContain(after, week);
        // Sans `to` : tout ce qui suit `from`, comme avant.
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

    [Fact]
    public async Task CHG_08_chaque_changement_porte_ses_CI_et_ne_decrit_pas_celui_d_un_autre_perimetre()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var admin = api.Client();
        async Task<int> Perimeter(string name) => Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"{name} {tag}" })));
        var (siege, usine) = (await Perimeter("Siège"), await Perimeter("Usine"));
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{siege}/assignments",
            new { principalType = "User", principalId = $"tiana.{tag}", principalDisplayName = "Tiana", role = "User" }));
        async Task<JsonElement> Ci(string title, int perimeterId) => await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title = $"{title}-{tag}", ciType = "Serveur", environment = "Production", status = "En service", perimeterId,
            ownerType = "User", ownerId = "owner", ownerDisplayName = "Owner"
        }));
        var (mine, other) = (await Ci("srv-siege", siege), await Ci("srv-usine", usine));
        var start = new DateTime(2032, 1, 5, 9, 0, 0, DateTimeKind.Utc).AddDays(7 * Random.Shared.Next(0, 40));
        async Task<JsonElement> Change(string title) => await Json(await admin.PostAsJsonAsync("/api/changes", new
        {
            title = $"{title} {tag}", changeType = "Normal", risk = "Faible", perimeterId = siege, plannedStart = start, plannedEnd = start.AddHours(2),
        }));
        var (linked, bare) = (await Change("Bascule"), await Change("Sans CI"));
        foreach (var ci in new[] { mine, other })
            await Json(await admin.PostAsJsonAsync("/api/links",
                new { fromType = "change", fromId = Id(linked), toReference = ci.GetProperty("reference").GetString() }));

        async Task<JsonElement[]> CisSeenBy(HttpClient c, JsonElement change) =>
            (await Json(await c.GetAsync($"/api/changes/schedule?from={Day(start)}&to={Day(start.AddDays(1))}"))).EnumerateArray()
            .Single(x => Id(x) == Id(change)).GetProperty("cis").EnumerateArray().ToArray();
        Assert.Equal([Id(mine), Id(other)], (await CisSeenBy(admin, linked)).Select(Id));
        Assert.Empty(await CisSeenBy(admin, bare));

        var seen = await CisSeenBy(api.Client("User", $"tiana.{tag}"), linked);
        Assert.Equal(2, seen.Length);
        Assert.Equal(Id(mine), Id(seen.Single(x => !x.GetProperty("hidden").GetBoolean())));
        var hidden = seen.Single(x => x.GetProperty("hidden").GetBoolean());
        Assert.Equal((0, "", "CI d'un autre périmètre"), (Id(hidden), hidden.GetProperty("reference").GetString(), hidden.GetProperty("title").GetString()));
    }
}
