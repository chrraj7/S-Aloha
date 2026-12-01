using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>
/// Chantier F15, étape 3a (audit du contenu des pages, constat 12) : un registre se lit par
/// pages, avec son total dans l'en-tête <c>X-Total-Count</c> ; sans <c>page</c>, la réponse reste
/// entière (serveur MCP, application mobile). Vues prédéfinies des incidents : majeurs, SLA en
/// risque ou dépassé.
/// </summary>
[Collection("api")]
public class RegistreF15Tests(ApiFixture api) : IAsyncLifetime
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

    private async Task<int> Incident(string title)
    {
        var e = await Json(await api.Client().PostAsJsonAsync("/api/incidents", new
        {
            title, description = "Signalé par la supervision", impact = "Moyen", urgency = "Moyenne",
        }));
        return e.GetProperty("id").GetInt32();
    }

    private static List<int> Ids(JsonElement list) => list.EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToList();

    [Fact]
    public async Task F15_un_registre_se_lit_par_pages_avec_son_total_et_reste_entier_sans_page()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var ids = new List<int>();
        for (var i = 1; i <= 7; i++) ids.Add(await Incident($"Imprimante {i} {tag}"));

        var first = await api.Client().GetAsync($"/api/incidents?q={tag}&page=1&size=5");
        var page1 = await Json(first);
        Assert.Equal("7", Assert.Single(first.Headers.GetValues("X-Total-Count")));
        Assert.Equal(5, page1.GetArrayLength());
        // Du plus récent au plus ancien : la première page commence par le dernier créé.
        Assert.Equal(ids[6], Ids(page1)[0]);

        var second = await api.Client().GetAsync($"/api/incidents?q={tag}&page=2&size=5");
        var page2 = await Json(second);
        Assert.Equal("7", Assert.Single(second.Headers.GetValues("X-Total-Count")));
        Assert.Equal([ids[1], ids[0]], Ids(page2));

        // Sans `page` : tout, sans en-tête (compatibilité des clients qui lisent la liste entière).
        var whole = await api.Client().GetAsync($"/api/incidents?q={tag}");
        Assert.Equal(7, (await Json(whole)).GetArrayLength());
        Assert.False(whole.Headers.Contains("X-Total-Count"));

        // Une taille hors bornes est ramenée entre 1 et 200.
        var tiny = await Json(await api.Client().GetAsync($"/api/incidents?q={tag}&page=1&size=0"));
        Assert.Equal(1, tiny.GetArrayLength());
    }

    [Fact]
    public async Task F15_vues_des_incidents_majeurs_et_sla_en_risque_paginees()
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
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, "En cours").SetProperty(i => i.ResolutionDueAt, due));
            await db.Incidents.Where(i => i.Id == calm)
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.ResolutionDueAt, DateTime.UtcNow.AddDays(10)));
        }

        Assert.Equal([major], Ids(await Json(await api.Client().GetAsync($"/api/incidents?q={tag}&major=1"))));

        // Filtre calculé (état du SLA) : appliqué avant la page, le total compte les seuls incidents retenus.
        var risk = await api.Client().GetAsync($"/api/incidents?q={tag}&sla=risque&page=1&size=25");
        Assert.Equal([breached], Ids(await Json(risk)));
        Assert.Equal("1", Assert.Single(risk.Headers.GetValues("X-Total-Count")));

        // Sans vue : les trois.
        Assert.Equal(3, (await Json(await api.Client().GetAsync($"/api/incidents?q={tag}"))).GetArrayLength());
    }
}
