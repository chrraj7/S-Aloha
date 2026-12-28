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
}
