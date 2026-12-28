using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Tafarina.Api.Core.Features;
using Tafarina.Api.Core.Perimeters;
using Tafarina.Api.Modules.IncidentManagement;

namespace Tafarina.Api.Tests;

/// <summary>
/// Chantier F15, étape 2a (audit du contenu des pages, constats 1, 2 et 4) : la console demande des
/// listes plafonnées et leur total ; elle montre les pannes probables du tri assisté et les
/// propositions de la CMDB assistée quand ces fonctionnalités sont activées ; un incident n'y est
/// compté qu'une fois.
/// </summary>
[Collection("api")]
public class ConsoleF15Tests(ApiFixture api) : IAsyncLifetime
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

    /// <summary>Un périmètre neuf dont <paramref name="manager"/> est gestionnaire.</summary>
    private async Task<int> ManagedPerimeter(string tag, string manager)
    {
        var perimeter = (await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" }))).GetProperty("id").GetInt32();
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = manager, PrincipalDisplayName = manager, Role = "Manager",
        });
        await db.SaveChangesAsync();
        return perimeter;
    }

    private async Task<int> Incident(int perimeter, string title)
    {
        var e = await Json(await api.Client().PostAsJsonAsync("/api/incidents", new
        {
            title, description = "Signalé par la supervision", impact = "Moyen", urgency = "Moyenne", perimeterId = perimeter,
        }));
        return e.GetProperty("id").GetInt32();
    }

    private static int Count(JsonElement list) => list.GetArrayLength();

    [Fact]
    public async Task F15_limit_plafonne_chaque_liste_et_rend_son_total_sans_changer_la_reponse_entiere()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await ManagedPerimeter(tag, manager);
        for (var i = 1; i <= 7; i++)
            await Json(await api.Client().PostAsJsonAsync("/api/problems", new
            {
                title = $"Problème {i} {tag}", description = "d", impact = "Moyen", urgency = "Moyenne", category = "Réseau", affectedService = "Messagerie",
                perimeterId = perimeter,
            }));

        var gest = api.Client("User", manager);
        var capped = await Json(await gest.GetAsync($"/api/console?perimeter={perimeter}&limit=5"));
        Assert.Equal(5, Count(capped.GetProperty("management").GetProperty("toQualify")));
        Assert.Equal(7, capped.GetProperty("totals").GetProperty("toQualify").GetInt32());

        // Sans `limit` : la réponse est entière (serveur MCP, application mobile), ses totaux à part (#823).
        var whole = await Json(await gest.GetAsync($"/api/console?perimeter={perimeter}"));
        Assert.Equal(7, Count(whole.GetProperty("management").GetProperty("toQualify")));
        Assert.Equal(7, whole.GetProperty("totals").GetProperty("toQualify").GetInt32());
    }

    [Fact]
    public async Task Issue_823_la_console_entiere_borne_chaque_liste_a_1000_lignes_et_rend_son_total()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await ManagedPerimeter(tag, manager);
        // 1 003 CI En service non vérifiés depuis 13 mois (CFG-15), dont le gestionnaire est propriétaire : les plus
        // anciens d'abord. Écrits en base d'un coup : 1 003 créations par l'API prendraient plusieurs minutes.
        var stale = DateTime.UtcNow.AddMonths(-14);
        await using (var db = api.Database())
        {
            for (var i = 1; i <= 1003; i++)
                db.ConfigurationItems.Add(new Tafarina.Api.Modules.ServiceConfigurationManagement.ConfigurationItem
                {
                    PerimeterId = perimeter, Reference = $"CB{tag}{i:0000}", Title = $"srv-{tag}-{i}", Status = "En service",
                    LastVerifiedAt = stale.AddMinutes(i), CreatedAt = stale, OwnerType = "User", OwnerId = manager, OwnerDisplayName = manager,
                });
            await db.SaveChangesAsync();
        }
        try
        {
            var gest = api.Client("User", manager);
            var whole = await Json(await gest.GetAsync($"/api/console?perimeter={perimeter}"));
            var totals = whole.GetProperty("totals");
            var toVerify = whole.GetProperty("management").GetProperty("cisToVerify");
            Assert.Equal(1000, Count(toVerify));
            Assert.Equal(1003, totals.GetProperty("cisToVerify").GetInt32());
            Assert.Equal($"srv-{tag}-1", toVerify[0].GetProperty("title").GetString());
            Assert.Equal($"srv-{tag}-1000", toVerify[999].GetProperty("title").GetString());
            Assert.Equal(1000, Count(whole.GetProperty("myCisToVerify")));
            Assert.Equal(1003, totals.GetProperty("myCisToVerify").GetInt32());

            // À l'ouverture (`limit`), le même total, compté en base.
            var capped = await Json(await gest.GetAsync($"/api/console?perimeter={perimeter}&limit=5"));
            Assert.Equal(5, Count(capped.GetProperty("management").GetProperty("cisToVerify")));
            Assert.Equal(1003, capped.GetProperty("totals").GetProperty("cisToVerify").GetInt32());
            Assert.Equal(1003, capped.GetProperty("totals").GetProperty("myCisToVerify").GetInt32());
        }
        finally
        {
            // Hors du périmètre neuf, la console de l'Admin compterait ces CI dans les autres tests.
            await using var db = api.Database();
            await db.ConfigurationItems.Where(c => c.PerimeterId == perimeter).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task F15_un_incident_de_mes_incidents_n_est_pas_recompte_dans_ceux_des_perimetres_geres()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await ManagedPerimeter(tag, manager);
        var mine = await Incident(perimeter, $"Messagerie lente {tag}");
        var other = await Incident(perimeter, $"Impression bloquée {tag}");
        await using (var db = api.Database())
        {
            // Hors délai tous les deux ; le premier est confié au gestionnaire.
            var due = DateTime.UtcNow.AddHours(-1);
            await db.Incidents.Where(i => i.Id == mine || i.Id == other)
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, "En cours").SetProperty(i => i.ResolutionDueAt, due));
            await db.Incidents.Where(i => i.Id == mine)
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.OwnerType, "User").SetProperty(i => i.OwnerId, manager));
        }

        var console = await Json(await api.Client("User", manager).GetAsync($"/api/console?perimeter={perimeter}"));
        var ids = (JsonElement list) => list.EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToList();
        Assert.Contains(mine, ids(console.GetProperty("mySlaIncidents")));
        Assert.DoesNotContain(mine, ids(console.GetProperty("management").GetProperty("slaIncidents")));
        Assert.Contains(other, ids(console.GetProperty("management").GetProperty("slaIncidents")));
    }

    [Fact]
    public async Task TRI_07_CMA_03_pannes_probables_et_propositions_paraissent_les_fonctionnalites_activees()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var manager = $"gest.{tag}";
        var perimeter = await ManagedPerimeter(tag, manager);
        var first = await Incident(perimeter, $"VPN injoignable {tag}");
        var second = await Incident(perimeter, $"Le VPN ne répond plus {tag}");
        var third = await Incident(perimeter, $"Connexion distante impossible {tag}");
        var ci = (await Json(await api.Client().PostAsJsonAsync("/api/configuration-items", new
        {
            title = $"srv-{tag}", ciType = "Serveur", environment = "Production", location = "Siège", status = "En service", perimeterId = perimeter,
            ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
        }))).GetProperty("id").GetInt32();
        await using (var db = api.Database())
        {
            db.ProbableOutages.Add(new ProbableOutage
            {
                PerimeterId = perimeter, Basis = "sens", Reasons = "Même symptôme",
                Members = [new() { IncidentId = first }, new() { IncidentId = second }, new() { IncidentId = third }],
            });
            Proposal Proposed(string field) => new()
            {
                Feature = FeatureCatalog.AssistedCmdb, TargetType = "ci", TargetId = ci, PerimeterId = perimeter, Field = field,
                Before = "avant", After = "après", Reasons = "Convention de nommage.",
            };
            db.Proposals.AddRange(Proposed("title"), Proposed("title"), Proposed("operatingSystem"));
            await db.SaveChangesAsync();
        }

        // Fonctionnalités coupées : ni pannes probables ni propositions (OPT-04).
        using (var off = Factory())
        {
            var m = (await Json(await As(off, manager, "User").GetAsync($"/api/console?perimeter={perimeter}"))).GetProperty("management");
            Assert.Equal(0, Count(m.GetProperty("probableOutages")));
            Assert.Equal(JsonValueKind.Null, m.GetProperty("assistedCmdb").ValueKind);
        }

        await using (var db = api.Database())
        {
            db.OptionalFeatures.AddRange(
                new OptionalFeature { Key = FeatureCatalog.AssistedTriage, Enabled = true, UpdatedAt = DateTime.UtcNow },
                new OptionalFeature { Key = FeatureCatalog.AssistedCmdb, Enabled = true, UpdatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        using var on = Factory();
        var management = (await Json(await As(on, manager, "User").GetAsync($"/api/console?perimeter={perimeter}"))).GetProperty("management");

        // Une ligne par panne : elle mène au parent proposé, le plus ancien incident du groupe.
        var outage = Assert.Single(management.GetProperty("probableOutages").EnumerateArray());
        Assert.Equal(first, outage.GetProperty("id").GetInt32());
        Assert.Equal("3 incidents ouverts sur un même service", outage.GetProperty("title").GetString());

        var assisted = management.GetProperty("assistedCmdb");
        Assert.Equal(3, assisted.GetProperty("total").GetInt32());
        var tasks = assisted.GetProperty("tasks").EnumerateArray().Select(t => (t.GetProperty("task").GetString(), t.GetProperty("count").GetInt32())).ToList();
        Assert.Equal([("rename", 2), ("normalize", 1)], tasks);
    }
}
