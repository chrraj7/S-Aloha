using System.Net;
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
/// Navigation (ADR-0027) : fiche ouverte par sa référence depuis la palette (NAV-03) et compteurs
/// des files de travail affichés dans le menu (NAV-04), bornés aux périmètres de l'utilisateur.
/// </summary>
[Collection("api")]
public class NavigationTests(ApiFixture api) : IAsyncLifetime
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

    private static HttpClient As(WebApplicationFactory<Program> factory, string username, string role)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token(username, role));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private async Task<int> Perimeter(HttpClient admin, string name) =>
        (await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name }))).GetProperty("id").GetInt32();

    private async Task Assign(int perimeter, string username, string role)
    {
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = username, PrincipalDisplayName = username, Role = role,
        });
        await db.SaveChangesAsync();
    }

    private static object Ci(string title, int perimeter) => new
    {
        title, ciType = "Serveur", environment = "Production", location = "Siège", status = "En service", perimeterId = perimeter,
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
    };

    private static Proposal Proposed(int ci, int perimeter, string status = Proposal.Open) => new()
    {
        Feature = FeatureCatalog.AssistedCmdb, TargetType = "ci", TargetId = ci, PerimeterId = perimeter, Field = "title",
        Before = "ancien", After = "nouveau", Reasons = "Convention de nommage.", Status = status,
    };

    [Fact]
    public async Task NAV_04_les_compteurs_ne_comptent_que_les_files_des_perimetres_geres_et_la_cmdb_assistee_activee()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var admin = api.Client();
        var mine = await Perimeter(admin, $"Site {tag}");
        var other = await Perimeter(admin, $"Autre {tag}");
        var manager = $"gest.{tag}";
        await Assign(mine, manager, "Manager");
        var ci = (await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci($"srv-{tag}", mine)))).GetProperty("id").GetInt32();
        var away = (await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci($"srv-autre-{tag}", other)))).GetProperty("id").GetInt32();
        await using (var db = api.Database())
        {
            // Sas : deux actifs à traiter dans le périmètre géré ; un ignoré et un d'ailleurs ne comptent pas.
            db.DiscoveredAssets.AddRange(
                new DiscoveredAsset { PerimeterId = mine, Hostname = $"pc1-{tag}", Status = DiscoveredAsset.ToReconcile },
                new DiscoveredAsset { PerimeterId = mine, Hostname = $"pc2-{tag}", Status = DiscoveredAsset.InConflict },
                new DiscoveredAsset { PerimeterId = mine, Hostname = $"pc3-{tag}", Status = DiscoveredAsset.Ignored },
                new DiscoveredAsset { PerimeterId = other, Hostname = $"pc4-{tag}", Status = DiscoveredAsset.ToReconcile });
            // Propositions : deux ouvertes ici ; une rejetée et une d'ailleurs ne comptent pas.
            db.Proposals.AddRange(Proposed(ci, mine), Proposed(ci, mine), Proposed(ci, mine, Proposal.Rejected), Proposed(away, other));
            await db.SaveChangesAsync();
        }

        // CMDB assistée coupée : le sas compte, les propositions non (OPT-04).
        using (var off = Factory())
        {
            var counters = await Json(await As(off, manager, "User").GetAsync("/api/console/counters"));
            Assert.Equal(2, counters.GetProperty("staging").GetInt32());
            Assert.Equal(0, counters.GetProperty("assistedCmdb").GetInt32());
        }

        await using (var db = api.Database())
        {
            db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedCmdb, Enabled = true, UpdatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        using var on = Factory();
        var gest = await Json(await As(on, manager, "User").GetAsync("/api/console/counters"));
        Assert.Equal(2, gest.GetProperty("staging").GetInt32());
        Assert.Equal(2, gest.GetProperty("assistedCmdb").GetInt32());

        // Qui ne gère aucun périmètre n'a pas de file : zéro, sans erreur.
        var user = await Json(await As(on, $"simple.{tag}", "User").GetAsync("/api/console/counters"));
        Assert.Equal(0, user.GetProperty("staging").GetInt32());
        Assert.Equal(0, user.GetProperty("assistedCmdb").GetInt32());

        // L'Admin voit tous les périmètres : au moins les files des deux sites.
        var all = await Json(await As(on, $"admin.{tag}", "Admin").GetAsync("/api/console/counters"));
        Assert.True(all.GetProperty("staging").GetInt32() >= 3);
        Assert.True(all.GetProperty("assistedCmdb").GetInt32() >= 3);
    }

    [Fact]
    public async Task NAV_03_une_reference_ouvre_sa_fiche_dans_ses_perimetres_et_n_existe_pas_ailleurs()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var admin = api.Client();
        var site = await Perimeter(admin, $"Site {tag}");
        var reader = $"lect.{tag}";
        await Assign(site, reader, "User");
        var incident = await Json(await admin.PostAsJsonAsync("/api/incidents", new
        {
            title = $"Messagerie lente {tag}", description = "Lenteurs", impact = "Moyen", urgency = "Moyenne", perimeterId = site,
        }));
        var reference = incident.GetProperty("reference").GetString()!;

        // Casse indifférente, espaces ignorés : le type et l'identifiant mènent à la fiche.
        var found = await Json(await api.Client("User", reader).GetAsync($"/api/links/resolve?reference=%20{reference.ToLower()}%20"));
        Assert.Equal("incident", found.GetProperty("type").GetString());
        Assert.Equal(incident.GetProperty("id").GetInt32(), found.GetProperty("id").GetInt32());
        Assert.Equal(reference, found.GetProperty("reference").GetString());

        // PER-08 : hors de ses périmètres, la référence n'existe pas ; une référence inconnue non plus.
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", $"ailleurs.{tag}").GetAsync($"/api/links/resolve?reference={reference}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", reader).GetAsync("/api/links/resolve?reference=INC-1999-9999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", reader).GetAsync("/api/links/resolve?reference=")).StatusCode);
    }
}
