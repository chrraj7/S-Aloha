using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Features;
using SAloha.Api.Core.Perimeters;
using SAloha.Api.Modules.ServiceConfigurationManagement;

namespace SAloha.Api.Tests;

/// <summary>
/// Navigation (ADR-0027): record opened by its reference from the palette (NAV-03) and counters
/// of the work queues shown in the menu (NAV-04), bounded to the user's perimeters.
/// </summary>
[Collection("api")]
public class NavigationTests(ApiFixture api) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    // Fresh host: the list of enabled features is kept 30 seconds per host (FeatureGate).
    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "S-Aloha")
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
        title, ciType = "Server", environment = "Production", location = "Siège", status = "In service", perimeterId = perimeter,
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
    };

    private static Proposal Proposed(int ci, int perimeter, string status = Proposal.Open) => new()
    {
        Feature = FeatureCatalog.AssistedCmdb, TargetType = "ci", TargetId = ci, PerimeterId = perimeter, Field = "title",
        Before = "ancien", After = "nouveau", Reasons = "Convention de nommage.", Status = status,
    };

    [Fact]
    public async Task NAV_04_the_counters_count_only_the_queues_of_the_managed_perimeters_and_the_enabled_assisted_cmdb()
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
            // Staging area: two assets to handle in the managed perimeter; an ignored one and one from elsewhere do not count.
            db.DiscoveredAssets.AddRange(
                new DiscoveredAsset { PerimeterId = mine, Hostname = $"pc1-{tag}", Status = DiscoveredAsset.ToReconcile },
                new DiscoveredAsset { PerimeterId = mine, Hostname = $"pc2-{tag}", Status = DiscoveredAsset.InConflict },
                new DiscoveredAsset { PerimeterId = mine, Hostname = $"pc3-{tag}", Status = DiscoveredAsset.Ignored },
                new DiscoveredAsset { PerimeterId = other, Hostname = $"pc4-{tag}", Status = DiscoveredAsset.ToReconcile });
            // Proposals: two open here; a rejected one and one from elsewhere do not count.
            db.Proposals.AddRange(Proposed(ci, mine), Proposed(ci, mine), Proposed(ci, mine, Proposal.Rejected), Proposed(away, other));
            await db.SaveChangesAsync();
        }

        // Assisted CMDB switched off: the staging area counts, the proposals do not (OPT-04).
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

        // Someone who manages no perimeter has no queue: zero, without an error.
        var user = await Json(await As(on, $"simple.{tag}", "User").GetAsync("/api/console/counters"));
        Assert.Equal(0, user.GetProperty("staging").GetInt32());
        Assert.Equal(0, user.GetProperty("assistedCmdb").GetInt32());

        // The Admin sees all perimeters: at least the queues of the two sites.
        var all = await Json(await As(on, $"admin.{tag}", "Admin").GetAsync("/api/console/counters"));
        Assert.True(all.GetProperty("staging").GetInt32() >= 3);
        Assert.True(all.GetProperty("assistedCmdb").GetInt32() >= 3);
    }

    [Fact]
    public async Task NAV_03_a_reference_opens_its_record_within_one_s_perimeters_and_does_not_exist_elsewhere()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var admin = api.Client();
        var site = await Perimeter(admin, $"Site {tag}");
        var reader = $"lect.{tag}";
        await Assign(site, reader, "User");
        var incident = await Json(await admin.PostAsJsonAsync("/api/incidents", new
        {
            title = $"Messagerie lente {tag}", description = "Lenteurs", impact = "Medium", urgency = "Medium", perimeterId = site,
        }));
        var reference = incident.GetProperty("reference").GetString()!;

        // Case-insensitive, spaces ignored: the type and the identifier lead to the record.
        var found = await Json(await api.Client("User", reader).GetAsync($"/api/links/resolve?reference=%20{reference.ToLower()}%20"));
        Assert.Equal("incident", found.GetProperty("type").GetString());
        Assert.Equal(incident.GetProperty("id").GetInt32(), found.GetProperty("id").GetInt32());
        Assert.Equal(reference, found.GetProperty("reference").GetString());

        // PER-08: outside one's perimeters, the reference does not exist; an unknown reference neither.
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", $"ailleurs.{tag}").GetAsync($"/api/links/resolve?reference={reference}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", reader).GetAsync("/api/links/resolve?reference=INC-1999-9999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client("User", reader).GetAsync("/api/links/resolve?reference=")).StatusCode);
    }
}
