using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SAloha.Api.Modules.ServiceContinuityManagement;

namespace SAloha.Api.Tests;

/// <summary>Gestion de la continuité des services, étape 6 (F20) : le catalogue embarqué des points de préparation (SCM-40), sans base.</summary>
public class PreparationCatalogTests
{
    [Fact]
    public void SCM_40_les_27_points_du_guide_quatre_sensibles_et_leur_origine()
    {
        var seed = PreparationPoints.Seed().ToList();
        Assert.Equal(27, seed.Count);
        Assert.Equal(Enumerable.Range(1, 27), seed.Select(p => p.Id));
        Assert.Equal(27, seed.Select(p => p.Reference).Distinct().Count());
        Assert.All(seed, p => Assert.Equal((PreparationPoint.FromGuide, true, ""), (p.Origin, p.Active, p.Description)));
        Assert.Equal(["IV.a", "VI.b", "VIII.b", "VIII.c"], seed.Where(p => p.Sensitive).Select(p => p.Reference));
        // Renommé, ou ajouté, un point n'est plus celui du guide.
        Assert.Equal(PreparationPoint.FromGuide, PreparationPoints.OriginOf("IX.a", "Les indispensables techniques", "Médias d'installation"));
        Assert.Equal(PreparationPoint.FromOrganisation, PreparationPoints.OriginOf("IX.a", "Les indispensables techniques", "Supports d'installation"));
        Assert.Equal(PreparationPoint.FromOrganisation, PreparationPoints.OriginOf("", "Chez nous", "Groupe électrogène"));
    }
}

/// <summary>Étape 6a (F20) : le référentiel des points de préparation, tenu par l'Admin (SCM-40).</summary>
[Collection("api-pratiques")]
public class PreparationPointsTests(ApiFixture api)
{
    private const string Url = "/api/settings/preparation-points";

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> Refusal(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.BadRequest)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"HTTP {(int)res.StatusCode} au lieu de {(int)expected} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    private static JsonElement Point(JsonElement list, Func<JsonElement, bool> which) => list.GetProperty("points").EnumerateArray().Single(which);

    [Fact]
    public async Task SCM_40_referentiel_des_points_de_preparation_structure_embarquee_et_points_de_l_organisation()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var admin = api.Client("Admin", $"admin.{tag}");
        // Réservé à l'Admin.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager", $"chef.{tag}").GetAsync(Url)).StatusCode);

        // La structure embarquée et sa source.
        var list = await Json(await admin.GetAsync(Url));
        var source = list.GetProperty("source");
        Assert.Equal(("ANSSI", "Préparer la remédiation", "version 1.0, janvier 2026"),
            (source.GetProperty("publisher").GetString(), source.GetProperty("title").GetString(), source.GetProperty("version").GetString()));
        Assert.Contains("n'engage pas l'ANSSI", source.GetProperty("notice").GetString());
        var media = Point(list, p => p.GetProperty("reference").GetString() == "IX.a");
        Assert.Equal(("Médias d'installation", "Les indispensables techniques", "Guide de l'ANSSI", false, true), (media.GetProperty("title").GetString(),
            media.GetProperty("theme").GetString(), media.GetProperty("origin").GetString(), media.GetProperty("sensitive").GetBoolean(), media.GetProperty("active").GetBoolean()));
        Assert.True(Point(list, p => p.GetProperty("reference").GetString() == "VIII.c").GetProperty("sensitive").GetBoolean());

        // L'organisation ajoute un point, le décrit, le dit sensible, le désactive : il est le sien.
        var added = Point(await Json(await admin.PutAsJsonAsync(Url, new { points = new[] { new { theme = "Chez nous", title = $"Groupe électrogène {tag}" } } })),
            p => p.GetProperty("title").GetString() == $"Groupe électrogène {tag}");
        var id = added.GetProperty("id").GetInt32();
        Assert.Equal(("Organisation", true, false), (added.GetProperty("origin").GetString(), added.GetProperty("active").GetBoolean(), added.GetProperty("sensitive").GetBoolean()));
        Assert.True(added.GetProperty("position").GetInt32() > 27);
        var changed = Point(await Json(await admin.PutAsJsonAsync(Url, new { points = new[] { new { id, description = "Plein fait chaque trimestre.", sensitive = true, active = false } } })),
            p => p.GetProperty("id").GetInt32() == id);
        Assert.Equal(("Plein fait chaque trimestre.", true, false, $"Groupe électrogène {tag}"), (changed.GetProperty("description").GetString(),
            changed.GetProperty("sensitive").GetBoolean(), changed.GetProperty("active").GetBoolean(), changed.GetProperty("title").GetString()));

        // Refus : rien à faire, point inconnu, intitulé vide ou trop long ; rien n'est alors enregistré.
        Assert.Contains("au moins un point", await Refusal(await admin.PutAsJsonAsync(Url, new { points = Array.Empty<object>() })));
        Assert.Contains("n'existe pas", await Refusal(await admin.PutAsJsonAsync(Url, new { points = new[] { new { id = 999999, title = "X" } } }), HttpStatusCode.NotFound));
        Assert.Contains("un thème et un intitulé", await Refusal(await admin.PutAsJsonAsync(Url, new { points = new object[] { new { id, active = true }, new { theme = "Chez nous", title = " " } } })));
        Assert.False(Point(await Json(await admin.GetAsync(Url)), p => p.GetProperty("id").GetInt32() == id).GetProperty("active").GetBoolean());
        await Refusal(await admin.PutAsJsonAsync(Url, new { points = new[] { new { id, title = new string('x', 201) } } }));
    }
}
