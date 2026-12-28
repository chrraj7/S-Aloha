using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.ServiceConfigurationManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// Chantier F15, étape 4b (audit du contenu des pages, constats 27 et 28) : le sas de staging se
/// lit filtré (`open` : à rapprocher et en conflit) et par pages, avec son total ; chaque actif
/// porte la proposition ouverte de la CMDB assistée quand la fonctionnalité est activée, sans
/// jamais décrire un CI candidat hors de portée.
/// </summary>
[Collection("api")]
public class SasF15Tests(ApiFixture api) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        // Le démarrage de l'API applique les migrations : lancé seul, ce test arrive avant elles.
        await api.Client().GetAsync("/health/live");
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    // Hôte neuf : la liste des fonctionnalités activées est gardée 30 secondes par hôte (FeatureGate).
    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "Tafarina")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .UseSetting("Features:Token", FakeFeaturesContainer.Token).UseSetting("Features:InternalPort", "8081"));

    private static HttpClient As(WebApplicationFactory<Program> factory, string username)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token(username, "User"));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();

    /// <summary>Un périmètre neuf dont <paramref name="manager"/> est gestionnaire.</summary>
    private async Task<int> Site(string tag, string manager)
    {
        var perimeter = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = manager, PrincipalDisplayName = manager, Role = "Manager",
        });
        await db.SaveChangesAsync();
        return perimeter;
    }

    private async Task<int> Ci(string title, int perimeter) => Id(await Json(await api.Client().PostAsJsonAsync("/api/configuration-items", new
    {
        title, ciType = "Serveur", environment = "Production", location = "Siège", status = "En service", perimeterId = perimeter,
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
    })));

    private async Task<int[]> Assets(int perimeter, params (string Host, string Status)[] rows)
    {
        await using var db = api.Database();
        var list = rows.Select((r, i) => new DiscoveredAsset
        {
            PerimeterId = perimeter, Hostname = r.Host, IpAddress = $"10.62.0.{i + 2}", DetectedType = "Serveur", Status = r.Status,
            LastSeenAt = DateTime.UtcNow.AddMinutes(-i),
        }).ToArray();
        db.DiscoveredAssets.AddRange(list);
        await db.SaveChangesAsync();
        return list.Select(a => a.Id).ToArray();
    }

    private static List<int> Ids(JsonElement list) => list.EnumerateArray().Select(Id).ToList();

    [Fact]
    public async Task F15_le_sas_se_lit_filtre_sur_les_actifs_a_traiter_et_par_pages_avec_son_total()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await Site(tag, manager);
        var ids = await Assets(perimeter, ($"srv-a-{tag}", DiscoveredAsset.ToReconcile), ($"srv-b-{tag}", DiscoveredAsset.ToReconcile),
            ($"srv-c-{tag}", DiscoveredAsset.InConflict), ($"srv-d-{tag}", DiscoveredAsset.Ignored));
        using var factory = Factory();
        var gest = As(factory, manager);

        // `open` : à rapprocher et en conflit, le conflit d'abord ; l'actif ignoré n'y est pas.
        var open = await gest.GetAsync($"/api/discovery/staging?q={tag}&open=true&page=1&size=2");
        Assert.Equal([ids[2], ids[0]], Ids(await Json(open)));
        Assert.Equal("3", Assert.Single(open.Headers.GetValues("X-Total-Count")));
        var next = await gest.GetAsync($"/api/discovery/staging?q={tag}&open=true&page=2&size=2");
        Assert.Equal([ids[1]], Ids(await Json(next)));

        // Sans `page` : la liste entière, sans en-tête (compatibilité) ; sans `open`, l'actif ignoré aussi.
        var whole = await gest.GetAsync($"/api/discovery/staging?q={tag}");
        Assert.Equal(4, (await Json(whole)).GetArrayLength());
        Assert.False(whole.Headers.Contains("X-Total-Count"));
    }

    [Fact]
    public async Task F15_CMA_08_chaque_actif_porte_sa_proposition_la_fonctionnalite_activee_jamais_un_CI_hors_de_portee()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await Site(tag, manager);
        var elsewhere = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Ailleurs {tag}" })));
        var visible = await Ci($"SRV-PAIE-{tag}", perimeter);
        var hidden = await Ci($"SRV-USINE-{tag}", elsewhere);
        var ids = await Assets(perimeter, ($"srvpaie-{tag}", DiscoveredAsset.ToReconcile), ($"srvusine-{tag}", DiscoveredAsset.ToReconcile),
            ($"imprimante-{tag}", DiscoveredAsset.ToReconcile));
        await using (var db = api.Database())
        {
            Proposal Proposed(int asset, string field, string after) => new()
            {
                Feature = FeatureCatalog.AssistedCmdb, TargetType = "asset", TargetId = asset, PerimeterId = perimeter, Field = field,
                Before = null, After = after, Reasons = "Même nom d'hôte.",
            };
            db.Proposals.AddRange(Proposed(ids[0], AssistedStaging.Candidate, visible.ToString()),
                Proposed(ids[1], AssistedStaging.Candidate, hidden.ToString()), Proposed(ids[2], AssistedStaging.Type, "Poste de travail"));
            await db.SaveChangesAsync();
        }

        // Fonctionnalité coupée : aucune proposition dans la liste (OPT-04).
        using (var off = Factory())
        {
            var rows = (await Json(await As(off, manager).GetAsync($"/api/discovery/staging?q={tag}&open=true&page=1"))).EnumerateArray();
            Assert.All(rows, r => Assert.False(r.TryGetProperty("assisted", out _)));
        }

        await using (var db = api.Database())
        {
            db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedCmdb, Enabled = true, UpdatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        using var on = Factory();
        var byId = (await Json(await As(on, manager).GetAsync($"/api/discovery/staging?q={tag}&open=true&page=1")))
            .EnumerateArray().ToDictionary(Id);
        var candidate = byId[ids[0]].GetProperty("assisted");
        Assert.Equal(AssistedStaging.Candidate, candidate.GetProperty("field").GetString());
        Assert.Equal(visible, candidate.GetProperty("ci").GetProperty("id").GetInt32());
        // Le CI candidat d'un autre périmètre ne se décrit pas (PER-05) : pas de proposition affichée.
        Assert.False(byId[ids[1]].TryGetProperty("assisted", out _));
        var type = byId[ids[2]].GetProperty("assisted");
        Assert.Equal(("ciType", "Poste de travail"), (type.GetProperty("field").GetString(), type.GetProperty("ciType").GetString()));
    }
}
