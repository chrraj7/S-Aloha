using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Tafarina.Api.Tests;

/// <summary>
/// #933 (décision du mainteneur du 2026-12-31, option B) : jeton de concurrence facultatif. La fiche lue rend sa
/// version (ETag) ; une modification qui la renvoie (If-Match) est refusée si la fiche a changé depuis, au lieu
/// d'effacer la modification d'un autre ; sans l'en-tête, rien ne change. Une requalification envoyée plusieurs
/// fois ne crée qu'un changement.
/// </summary>
[Collection("api-pratiques")]
public class ConcurrencyTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    private static object Incident(string title, string description = "d", string impact = "Faible") => new
    {
        title, description, impact, urgency = "Faible", category = "Test", affectedService = "Test"
    };

    private static async Task<HttpResponseMessage> Put(HttpClient client, string url, object dto, string? version)
    {
        var message = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(dto) };
        if (version is not null) message.Headers.TryAddWithoutValidation("If-Match", version);
        return await client.SendAsync(message);
    }

    [Fact]
    public async Task Une_modification_sur_une_version_perimee_est_refusee_sans_effacer_l_autre()
    {
        var first = api.Client("User", "conc933.premier");
        var second = api.Client("User", "conc933.second");
        var url = $"/api/incidents/{Id(await Json(await first.PostAsJsonAsync("/api/incidents", Incident("Messagerie lente conc933"))))}";
        // Les deux ouvrent la fiche : même version.
        var read = await first.GetAsync(url);
        var version = read.Headers.ETag?.Tag;
        Assert.NotNull(version);
        Assert.Equal(version, (await second.GetAsync(url)).Headers.ETag?.Tag);

        // Le premier écrit un diagnostic : nouvelle version rendue.
        var saved = await Put(first, url, Incident("Messagerie lente conc933", description: "Quota du serveur atteint"), version);
        await Json(saved);
        Assert.NotEqual(version, saved.Headers.ETag?.Tag);

        // Le second change l'impact sur la version lue avant : refusé, le diagnostic reste.
        var stale = await Put(second, url, Incident("Messagerie lente conc933", impact: "Élevé"), version);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Contains("modifié depuis votre lecture", await stale.Content.ReadAsStringAsync());
        var kept = await Json(await first.GetAsync(url));
        Assert.Equal(("Quota du serveur atteint", "Faible"), (kept.GetProperty("description").GetString(), kept.GetProperty("impact").GetString()));

        // Relue, la fiche se modifie avec sa nouvelle version ; la version rendue est celle qu'une lecture rend.
        var fresh = (await second.GetAsync(url)).Headers.ETag?.Tag;
        var again = await Put(second, url, Incident("Messagerie lente conc933", description: "Quota du serveur atteint", impact: "Élevé"), fresh);
        Assert.Equal("Élevé", (await Json(again)).GetProperty("impact").GetString());
        Assert.Equal(again.Headers.ETag?.Tag, (await first.GetAsync(url)).Headers.ETag?.Tag);

        // En-tête illisible : refusé ; « * » ou pas d'en-tête : comme avant (client mobile, outil MCP).
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(second, url, Incident("Messagerie lente conc933"), "\"abc\"")).StatusCode);
        await Json(await Put(second, url, Incident("Messagerie lente conc933", description: "Sans version"), "*"));
        await Json(await Put(second, url, Incident("Messagerie lente conc933", description: "Sans version"), null));
    }

    [Fact]
    public async Task Une_version_perimee_ne_revele_rien_hors_de_la_fiche_visible()
    {
        var owner = api.Client("User", "conc933.auteur");
        var url = $"/api/incidents/{Id(await Json(await owner.PostAsJsonAsync("/api/incidents", Incident("Imprimante conc933"))))}";
        // Un compte d'un autre périmètre reçoit le refus habituel, pas 409 : la version ne se sonde pas.
        var admin = api.Client();
        var usine = Id(await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = "Usine conc933" })));
        await Json(await admin.PostAsJsonAsync($"/api/admin/perimeters/{usine}/assignments",
            new { principalType = "User", principalId = "conc933.usine", principalDisplayName = "conc933.usine", role = "User" }));
        var outsider = api.Client("User", "conc933.usine");
        Assert.Equal(HttpStatusCode.NotFound, (await Put(outsider, url, Incident("Imprimante conc933"), "\"1\"")).StatusCode);
    }

    [Fact]
    public async Task Quatre_requalifications_simultanees_ne_creent_qu_un_changement()
    {
        var requester = api.Client("User", "conc933.demandeur");
        var r = await Json(await requester.PostAsJsonAsync("/api/requests", new
        {
            title = "Lien réseau vers l'annexe conc933", requestedItem = "Poste de travail",
            ownerType = "User", ownerId = "tech.req", ownerDisplayName = "Tech"
        }));
        var url = $"/api/requests/{Id(r)}/requalify";
        var sent = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            requester.PostAsJsonAsync(url, new { target = "change", reason = "Travaux hors catalogue" })));
        Assert.Equal(1, sent.Count(s => s.StatusCode == HttpStatusCode.OK));
        Assert.Equal(3, sent.Count(s => s.StatusCode == HttpStatusCode.BadRequest));
        await using var db = api.Database();
        Assert.Equal(1, await db.ItemLinks.CountAsync(l => l.FromType == "request" && l.FromId == Id(r) && l.ToType == "change"));
    }
}
