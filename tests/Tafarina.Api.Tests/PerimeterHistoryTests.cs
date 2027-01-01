using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tafarina.Api.Tests;

/// <summary>
/// PER-08 hors des listes de liens : l'historique d'une fiche (SOC-20), les conflits de calendrier (CHG-09) et le refus d'autoriser un changement en conflit
/// (CHG-22) ne nomment pas l'enregistrement d'un autre périmètre.
/// </summary>
[Collection("api")]
public class PerimeterHistoryTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    /// <summary>Siège et Usine ; Tiana User du Siège ; Lova et Rado Managers du Siège.</summary>
    private async Task<(int Siege, int Usine, HttpClient Tiana, HttpClient Lova, HttpClient Rado)> Setup(string tag)
    {
        var admin = api.Client();
        var siege = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Siège {tag}" })));
        var usine = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Usine {tag}" })));
        async Task Assign(int p, string id, string role) =>
            await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{p}/assignments",
                new { principalType = "User", principalId = id, principalDisplayName = id, role }));
        await Assign(siege, $"tiana.{tag}", "User");
        await Assign(siege, $"lova.{tag}", "Manager");
        await Assign(siege, $"rado.{tag}", "Manager");
        return (siege, usine, api.Client("User", $"tiana.{tag}"), api.Client("User", $"lova.{tag}"), api.Client("User", $"rado.{tag}"));
    }

    private static object Ci(string title, int perimeter) => new
    {
        title, ciType = "Serveur", environment = "Production", status = "En service", perimeterId = perimeter,
        ownerType = "User", ownerId = "owner.perhist", ownerDisplayName = "Owner"
    };

    [Fact]
    public async Task PER_08_SOC_20_l_historique_ne_nomme_pas_l_extremite_d_un_lien_d_un_autre_perimetre()
    {
        var (siege, usine, tiana, _, _) = await Setup("per08h");
        var admin = api.Client();
        var mine = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-siege-per08h", siege)));
        var voisin = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-voisin-per08h", siege)));
        var other = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-usine-per08h", usine)));
        foreach (var to in new[] { other, voisin })
            await Json(await admin.PostAsJsonAsync($"/api/configuration-items/{Id(mine)}/relations",
                new { targetReference = Ref(to), type = "Dépend de" }));
        var incident = await Json(await admin.PostAsJsonAsync("/api/incidents", new
        {
            title = "Incident Usine per08h", description = "Panne", impact = "Moyen", urgency = "Moyenne", perimeterId = usine
        }));
        var link = await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "ci", fromId = Id(mine), toReference = Ref(incident) }));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/links/{link.GetProperty("linkId").GetInt32()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/configuration-items/{Id(other)}")).StatusCode);

        var history = (await Json(await tiana.GetAsync($"/api/audit?type=ci&id={Id(mine)}"))).EnumerateArray().ToList();
        string? Cited(JsonElement a) => a.GetProperty("action").GetString() == "Lien retiré"
            ? a.GetProperty("oldValue").GetString() : a.GetProperty("newValue").GetString();
        var lines = history.Where(a => a.GetProperty("action").GetString() is "Lien ajouté" or "Lien retiré").Select(Cited).ToList();
        // Témoin : le CI du Siège reste nommé ; la relation et le lien (ajouté puis retiré) vers l'Usine ne le sont pas.
        Assert.Contains(Ref(voisin), lines);
        Assert.Equal(3, lines.Count(l => l == "Enregistrement d'un autre périmètre"));
        var body = await tiana.GetStringAsync($"/api/audit?type=ci&id={Id(mine)}");
        Assert.DoesNotContain(Ref(other), body);
        Assert.DoesNotContain(Ref(incident), body);
        // L'Admin lit les références.
        var full = await admin.GetStringAsync($"/api/audit?type=ci&id={Id(mine)}");
        Assert.Contains(Ref(other), full);
        Assert.Contains(Ref(incident), full);
    }

    [Fact]
    public async Task PER_08_CHG_22_le_refus_d_autoriser_ne_nomme_pas_le_changement_d_un_autre_perimetre()
    {
        var (siege, usine, _, lova, rado) = await Setup("per08c");
        var admin = api.Client();
        var slot = DateTime.UtcNow.Date.AddDays(85).AddHours(20);
        object Change(string title, string? status, int perimeter) => new
        {
            title, changeType = "Normal", risk = "Moyen", status, ownerType = "User", ownerId = "lova.per08c", ownerDisplayName = "Lova",
            plannedStart = slot, plannedEnd = slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer",
            perimeterId = perimeter
        };
        var ci = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-chg-per08c", siege)));
        var voisin = await Json(await admin.PostAsJsonAsync("/api/changes", Change("Voisin Siège per08c", null, siege)));
        var other = await Json(await admin.PostAsJsonAsync("/api/changes", Change("Usine per08c", null, usine)));
        var c = await Json(await lova.PostAsJsonAsync("/api/changes", Change("Siège per08c", null, siege)));
        foreach (var x in new[] { voisin, other, c })
            await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "change", fromId = Id(x), toReference = Ref(ci) }));
        var url = $"/api/changes/{Id(c)}";
        await Json(await lova.PutAsJsonAsync(url, Change("Siège per08c", "Évalué", siege)));

        var refused = await rado.PutAsJsonAsync(url, Change("Siège per08c", "Autorisé", siege));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var message = await refused.Content.ReadAsStringAsync();
        // Témoin : le changement du Siège est cité ; celui de l'Usine, compté sans être nommé.
        Assert.Contains(Ref(voisin), message);
        Assert.DoesNotContain(Ref(other), message);
        Assert.Contains("un changement d'un autre périmètre", message);
    }

    [Fact]
    public async Task PER_08_CHG_09_CHG_22_un_conflit_ne_decrit_pas_le_CI_d_un_autre_perimetre()
    {
        var (siege, usine, tiana, lova, rado) = await Setup("per08ci");
        var admin = api.Client();
        var slot = DateTime.UtcNow.Date.AddDays(86).AddHours(20);
        object Change(string title, string? status) => new
        {
            title, changeType = "Normal", risk = "Moyen", status, ownerType = "User", ownerId = "lova.per08ci", ownerDisplayName = "Lova",
            plannedStart = slot, plannedEnd = slot.AddHours(2), implementationPlan = "Appliquer", backoutPlan = "Restaurer",
            perimeterId = siege
        };
        var ci = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci("srv-usine-per08ci", usine)));
        var voisin = await Json(await admin.PostAsJsonAsync("/api/changes", Change("Voisin Siège per08ci", null)));
        var c = await Json(await lova.PostAsJsonAsync("/api/changes", Change("Siège per08ci", null)));
        foreach (var x in new[] { voisin, c })
            await Json(await admin.PostAsJsonAsync("/api/links", new { fromType = "change", fromId = Id(x), toReference = Ref(ci) }));
        Assert.Equal(HttpStatusCode.NotFound, (await tiana.GetAsync($"/api/configuration-items/{Id(ci)}")).StatusCode);

        // Fiche : le conflit reste compté, avec le changement du Siège, sans décrire le CI de l'Usine.
        var conflicts = (await Json(await tiana.GetAsync($"/api/changes/{Id(c)}/conflicts"))).EnumerateArray().ToList();
        var conflict = Assert.Single(conflicts);
        Assert.Equal(Ref(voisin), conflict.GetProperty("changeReference").GetString());
        Assert.Equal(0, conflict.GetProperty("ciId").GetInt32());
        Assert.Equal("", conflict.GetProperty("ciReference").GetString());
        Assert.Equal("CI d'un autre périmètre", conflict.GetProperty("ciTitle").GetString());
        var fiche = await tiana.GetStringAsync($"/api/changes/{Id(c)}/conflicts");
        Assert.DoesNotContain(Ref(ci), fiche);
        Assert.DoesNotContain("srv-usine-per08ci", fiche);

        // Calendrier : même chose dans le champ conflicts.
        var from = slot.Date.ToString("yyyy-MM-dd");
        var to = slot.Date.AddDays(1).ToString("yyyy-MM-dd");
        var schedule = await tiana.GetStringAsync($"/api/changes/schedule?from={from}&to={to}");
        Assert.Contains(Ref(c), schedule);
        Assert.DoesNotContain(Ref(ci), schedule);
        Assert.DoesNotContain("srv-usine-per08ci", schedule);

        // Refus de CHG-22 : le CI est compté sans être nommé.
        var url = $"/api/changes/{Id(c)}";
        await Json(await lova.PutAsJsonAsync(url, Change("Siège per08ci", "Évalué")));
        var refused = await rado.PutAsJsonAsync(url, Change("Siège per08ci", "Autorisé"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var message = await refused.Content.ReadAsStringAsync();
        Assert.Contains(Ref(voisin), message);
        Assert.DoesNotContain(Ref(ci), message);
        Assert.Contains("(CI d'un autre périmètre)", message);

        // Témoin : un compte qui voit les deux périmètres lit le CI.
        var full = await admin.GetStringAsync($"/api/changes/{Id(c)}/conflicts");
        Assert.Contains(Ref(ci), full);
        Assert.Contains("srv-usine-per08ci", full);
        Assert.Contains(Ref(ci), await admin.GetStringAsync($"/api/changes/schedule?from={from}&to={to}"));
    }
}
