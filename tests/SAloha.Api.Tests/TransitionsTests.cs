using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>Transitions contraintes (SOC-05) : seules celles du tableau § 4 de chaque pratique.</summary>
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
    public async Task Une_transition_non_listee_est_refusee_avec_les_statuts_accessibles()
    {
        var c = api.Client("Manager");
        var i = await Json(await c.PostAsJsonAsync("/api/incidents", Incident()));
        var message = await Refused(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("On hold")));
        Assert.Equal("Transition de « Nouveau » vers « En attente » non permise. Depuis « Nouveau » : « En cours », « Résolu ».", message);
    }

    [Fact]
    public async Task Un_statut_final_n_a_plus_de_transition()
    {
        var c = api.Client("Manager");
        var i = await Json(await c.PostAsJsonAsync("/api/incidents", Incident()));
        foreach (var status in new[] { "Resolved", "Closed" })
            await Json(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident(status)));
        var message = await Refused(await c.PutAsJsonAsync($"/api/incidents/{Id(i)}", Incident("In progress")));
        Assert.Contains("« Clos » est un statut final", message);
    }

    [Fact]
    public async Task Le_gestionnaire_est_lui_aussi_tenu_par_les_transitions()
    {
        // Demandé → Autorisé saute l'évaluation (CHG-11) : refusé même à un Manager.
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
        // CHG-21 : un autre gestionnaire que le demandeur autorise.
        await Json(await api.Client("Manager", "chef.transitions").PutAsJsonAsync($"/api/changes/{Id(c)}", dto with { status = "Authorised" }));
    }

    [Fact]
    public async Task Un_article_publie_ne_se_depublie_pas_a_la_main_mais_s_archive()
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
    public async Task Probleme_resolu_seulement_apres_analyse_et_rouvrable_une_fois_clos()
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
    public async Task Chaque_pratique_expose_son_graphe_de_transitions(string path, string? final)
    {
        var graph = await Json(await api.Client("User").GetAsync($"{path}/transitions"));
        Assert.True(graph.EnumerateObject().Count() >= 3);
        if (final is not null) Assert.Empty(graph.GetProperty(final).EnumerateArray());
    }
}
