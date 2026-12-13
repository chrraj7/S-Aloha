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

/// <summary>Assisted CMDB: running and following an analysis (CMA-01), managers of the perimeter, one at a time.</summary>
[Collection("api-fonctionnalites")]
public class AssistedCmdbAnalysesTests(ApiFixture api) : IAsyncLifetime
{
    private const string Path = "/api/assisted-cmdb/analyses";

    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await ResetAsync();
    }

    public Task DisposeAsync() => ResetAsync();

    private async Task ResetAsync()
    {
        await using var db = api.Database();
        await db.AssistedCmdbAnalyses.ExecuteDeleteAsync();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    private async Task EnableAsync()
    {
        await using var db = api.Database();
        db.OptionalFeatures.Add(new OptionalFeature
        {
            Key = FeatureCatalog.AssistedCmdb, Enabled = true, UpdatedAt = DateTime.UtcNow,
            // All tasks offered (CMA-12: by default, those measured below 70 % are switched off, CMA-11).
            SettingsJson = """{"tasks":["rename","normalize","reclassify","merge","relate","criticality"]}""",
        });
        await db.SaveChangesAsync();
    }

    /// <summary>A fresh host reads the state of the features again (the guard keeps it in memory).</summary>
    private WebApplicationFactory<Program> Factory(int maxItems = 500) => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "S-Aloha")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .UseSetting("AssistedCmdb:MaxItems", maxItems.ToString()));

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

    private static async Task<string> Message(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"HTTP {(int)res.StatusCode} au lieu de {(int)expected} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    /// <summary>A fresh perimeter, its manager and two CIs (one in service, one retired).</summary>
    private async Task<(int Perimeter, string Manager, int[] Cis)> SiteAsync()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var admin = api.Client();
        var perimeter = (await Json(await admin.PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" }))).GetProperty("id").GetInt32();
        var manager = $"gest.{tag}";
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment
            {
                PerimeterId = perimeter, PrincipalType = "User", PrincipalId = manager, PrincipalDisplayName = "Gestionnaire du site", Role = "Manager",
            });
            await db.SaveChangesAsync();
        }
        var cis = new List<int>();
        foreach (var (title, status) in new[] { ($"srvpaie-{tag}", "In service"), ($"ancien-{tag}", "Retired") })
            cis.Add((await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
            {
                title, ciType = "Server", environment = "Production", location = "Siège", status, perimeterId = perimeter,
                ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
            }))).GetProperty("id").GetInt32());
        return (perimeter, manager, cis.ToArray());
    }

    [Fact]
    public async Task CMA_01_a_manager_runs_an_analysis_of_the_perimeter_queued_only_one_at_a_time()
    {
        var (perimeter, manager, cis) = await SiteAsync();
        // Assisted CMDB switched off: the route does not exist (OPT-04).
        using (var off = Factory())
            Assert.Equal(HttpStatusCode.NotFound, (await As(off, manager, "User").PostAsJsonAsync(Path, new { perimeterId = perimeter, tasks = new[] { "rename" } })).StatusCode);

        await EnableAsync();
        using var factory = Factory();
        var gest = As(factory, manager, "User");   // manager through their assignment to the perimeter (PER-03)
        var res = await gest.PostAsJsonAsync(Path, new { perimeterId = perimeter, tasks = new[] { "rename", "normalize", "rename" } });
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var a = await Json(res);
        Assert.Equal(("Queued", true, 1, manager), (a.GetProperty("status").GetString(), a.GetProperty("wholePerimeter").GetBoolean(),
            a.GetProperty("itemCount").GetInt32(), a.GetProperty("requestedBy").GetString()));   // the retired CI is not counted
        Assert.Equal(["rename", "normalize"], a.GetProperty("tasks").EnumerateArray().Select(t => t.GetString()));

        // Only one at a time per perimeter.
        Assert.Contains("already queued", await Message(await gest.PostAsJsonAsync(Path, new { perimeterId = perimeter, tasks = new[] { "reclassify" } }),
            HttpStatusCode.Conflict));

        // Follow-up: the perimeter's list and the record; another manager does not see it.
        var id = a.GetProperty("id").GetInt32();
        Assert.Equal(id, (await Json(await gest.GetAsync($"{Path}?perimeter={perimeter}")))[0].GetProperty("id").GetInt32());
        Assert.Equal("Queued", (await Json(await gest.GetAsync($"{Path}/{id}"))).GetProperty("status").GetString());
        var other = As(factory, "gest.ailleurs", "User");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"{Path}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync($"{Path}?perimeter={perimeter}")).StatusCode);

        // Without a report from the container for 30 minutes, the analysis is interrupted and no longer blocks.
        await using (var db = api.Database())
            await db.AssistedCmdbAnalyses.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, DateTime.UtcNow.AddMinutes(-31)));
        var next = await gest.PostAsJsonAsync(Path, new { perimeterId = perimeter, tasks = new[] { "reclassify" }, configurationItemIds = new[] { cis[0] } });
        Assert.Equal(HttpStatusCode.Accepted, next.StatusCode);
        var stale = await Json(await gest.GetAsync($"{Path}/{id}"));
        Assert.Equal("Failed", stale.GetProperty("status").GetString());
        Assert.Contains("no report from the container", stale.GetProperty("reason").GetString());
        Assert.False((await Json(next)).GetProperty("wholePerimeter").GetBoolean());
    }

    [Fact]
    public async Task CMA_01_refused_outside_manager_unknown_task_selection_outside_perimeter_or_too_large()
    {
        var (perimeter, manager, cis) = await SiteAsync();
        var (otherPerimeter, _, otherCis) = await SiteAsync();
        await EnableAsync();
        using var factory = Factory(maxItems: 1);
        var gest = As(factory, manager, "User");

        // A user of the perimeter who does not manage it: 403; a perimeter they cannot see: 403.
        await using (var db = api.Database())
        {
            db.PerimeterAssignments.Add(new PerimeterAssignment
            {
                PerimeterId = perimeter, PrincipalType = "User", PrincipalId = "agent.simple", PrincipalDisplayName = "Agent", Role = "User",
            });
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden,
            (await As(factory, "agent.simple", "User").PostAsJsonAsync(Path, new { perimeterId = perimeter, tasks = new[] { "rename" } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await gest.PostAsJsonAsync(Path, new { perimeterId = otherPerimeter, tasks = new[] { "rename" } })).StatusCode);

        Assert.Contains("at least one task", await Message(await gest.PostAsJsonAsync(Path, new { perimeterId = perimeter, tasks = Array.Empty<string>() }),
            HttpStatusCode.BadRequest));
        Assert.Contains("Unknown task", await Message(await gest.PostAsJsonAsync(Path, new { perimeterId = perimeter, tasks = new[] { "supprimer" } }),
            HttpStatusCode.BadRequest));
        // A CI from another perimeter: refused; more CIs than the limit (1 here): refused.
        Assert.Contains("outside the analysis perimeter", await Message(await gest.PostAsJsonAsync(Path,
            new { perimeterId = perimeter, tasks = new[] { "rename" }, configurationItemIds = new[] { otherCis[0] } }), HttpStatusCode.BadRequest));
        Assert.Contains("1 CIs at most", await Message(await gest.PostAsJsonAsync(Path,
            new { perimeterId = perimeter, tasks = new[] { "rename" }, configurationItemIds = cis }), HttpStatusCode.BadRequest));
        await using (var db = api.Database()) Assert.False(await db.AssistedCmdbAnalyses.AnyAsync(a => a.PerimeterId == perimeter));
    }
}
