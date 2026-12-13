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

/// <summary>Assisted CMDB: staging area assistance (CMA-08), proposals on the assets decided at reconciliation (CFG-40).</summary>
[Collection("api-fonctionnalites")]
public class AssistedCmdbStagingTests(ApiFixture api) : IAsyncLifetime
{
    private const string Queue = "/api/assisted-cmdb/proposals";

    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
        await db.Proposals.Where(p => p.Feature == FeatureCatalog.AssistedCmdb).ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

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
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement;
    }

    private static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
    private static string Ref(JsonElement e) => e.GetProperty("reference").GetString()!;

    /// <summary>Delivery by the container, on the internal port (OPT-14): HTTP status and body.</summary>
    private static async Task<(int Status, string Body)> Propose(WebApplicationFactory<Program> host, int ci, string field, string after,
        string reasons = "Même rôle, même système : probable doublon.")
    {
        var context = await host.Server.SendAsync(c =>
        {
            c.Request.Method = "POST"; c.Request.Path = "/internal/proposals"; c.Connection.LocalPort = 8081;
            c.Request.Headers.Authorization = $"Bearer {FakeFeaturesContainer.Token}";
            c.Request.ContentType = "application/json";
            c.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new
            {
                feature = FeatureCatalog.AssistedCmdb, targetType = "ci", targetId = ci, field, after, reasons,
                cited = Array.Empty<object>(), confidence = (double?)null,
            }));
        });
        return (context.Response.StatusCode, await new StreamReader(context.Response.Body).ReadToEndAsync());
    }

    private static async Task<string> Internal(WebApplicationFactory<Program> host, string path)
    {
        var context = await host.Server.SendAsync(c =>
        {
            c.Request.Method = "GET"; c.Request.Path = path.Split('?')[0]; c.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString("?" + path.Split('?')[1]);
            c.Connection.LocalPort = 8081; c.Request.Headers.Authorization = $"Bearer {FakeFeaturesContainer.Token}";
        });
        Assert.Equal(200, context.Response.StatusCode);
        return await new StreamReader(context.Response.Body).ReadToEndAsync();
    }

    private static object Ci(string title, int perimeter, string environment = "Production") => new
    {
        title, ciType = "Server", environment, location = "Siège", status = "In service", perimeterId = perimeter,
        ownerType = "User", ownerId = "ci.owner", ownerDisplayName = "Owner",
    };

    /// <summary>A perimeter with its manager and an agent (<c>agent.&lt;tag&gt;</c>), the Assisted CMDB enabled.</summary>
    private async Task<(int Perimeter, string Manager)> SiteAsync(string tag)
    {
        var perimeter = Id(await Json(await api.Client().PostAsJsonAsync("/api/admin/perimeters", new { name = $"Site {tag}" })));
        var manager = $"gest.{tag}";
        await using var db = api.Database();
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = manager, PrincipalDisplayName = "Gestionnaire", Role = "Manager",
        });
        db.PerimeterAssignments.Add(new PerimeterAssignment
        {
            PerimeterId = perimeter, PrincipalType = "User", PrincipalId = $"agent.{tag}", PrincipalDisplayName = "Agent", Role = "User",
        });
        if (!await db.OptionalFeatures.AnyAsync(f => f.Key == FeatureCatalog.AssistedCmdb))
            db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedCmdb, Enabled = true, UpdatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        return (perimeter, manager);
    }

    [Fact]
    public async Task CMA_08_assets_left_in_the_staging_area_receive_a_candidate_CI_or_a_type_decided_at_reconciliation()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var (perimeter, manager) = await SiteAsync(tag);
        var (elsewhere, _) = await SiteAsync($"{tag}b");
        var admin = api.Client();
        var server = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci($"srvpaie-{tag}", perimeter)));
        var app = await Json(await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title = $"Paie {tag}", ciType = "Application", environment = "Production", location = "Siège", status = "Scheduled", perimeterId = perimeter,
        }));
        var usine = await Json(await admin.PostAsJsonAsync("/api/configuration-items", Ci($"srv-usine-{tag}", elsewhere)));

        // The task carries the "Analyse with the Assisted CMDB" option.
        var job = await Json(await admin.PostAsJsonAsync("/api/discovery/jobs", new
        {
            name = $"Balayage {tag}", scanType = "IpSweep", targetRange = "10.61.0.0/28", frequencyHours = 0, perimeterId = perimeter, assistedCmdb = true,
        }));
        Assert.True(job.GetProperty("assistedCmdb").GetBoolean());
        int a1, a2, other;
        await using (var db = api.Database())
        {
            DiscoveredAsset A(string host, string status = DiscoveredAsset.ToReconcile, int? matched = null) => new()
            {
                PerimeterId = perimeter, Hostname = host, IpAddress = $"10.61.0.{Random.Shared.Next(2, 250)}", DetectedType = "Server", Status = status,
                MatchedCiId = matched, JobId = Id(job),
            };
            var list = new[] { A($"srvpaie-{tag}.siege.local"), A($"imprimante-{tag}"), A($"vu-{tag}", DiscoveredAsset.Reconciled, Id(server)),
                A($"apparie-{tag}", DiscoveredAsset.ToReconcile, Id(server)) };
            db.DiscoveredAssets.AddRange(list);
            await db.SaveChangesAsync();
            (a1, a2, other) = (list[0].Id, list[1].Id, list[3].Id);
        }

        using var factory = Factory();
        // OPT-13: only the assets left unreconciled by CFG-41 are handed to the container.
        var read = JsonDocument.Parse(await Internal(factory, $"/internal/discovery/staging?job={Id(job)}")).RootElement;
        Assert.Equal([a1, a2], read.GetProperty("assets").EnumerateArray().Select(a => a.GetProperty("id").GetInt32()));

        // OPT-14: a candidate CI of the perimeter, server or equipment, not retired; a type from the list.
        Assert.Equal(400, (await PropositionActif(factory, a1, "matchedCiId", Id(app).ToString())).Status);
        Assert.Equal(400, (await PropositionActif(factory, a1, "matchedCiId", Id(usine).ToString())).Status);
        Assert.Equal(400, (await PropositionActif(factory, a2, "ciType", "Imprimante")).Status);
        Assert.Equal(201, (await PropositionActif(factory, a1, "matchedCiId", Id(server).ToString(), "Même nom d'hôte que le CI.")).Status);
        Assert.Equal(201, (await PropositionActif(factory, a1, "ciType", "Network")).Status);
        Assert.Equal(201, (await PropositionActif(factory, a2, "ciType", "Workstation", "Ports d'impression ouverts.")).Status);

        // The asset record, for the perimeter's manager only.
        var gest = As(factory, manager, "User");
        var shown = (await Json(await gest.GetAsync($"/api/discovery/staging/{a1}/proposals"))).EnumerateArray().ToList();
        Assert.Equal((Ref(server), "Même nom d'hôte que le CI."), (shown[0].GetProperty("candidate").GetProperty("reference").GetString(),
            shown[0].GetProperty("reasons").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await As(factory, "gest.ailleurs", "User").GetAsync($"/api/discovery/staging/{a1}/proposals")).StatusCode);

        // CFG-40 decides: reconciling with the candidate accepts it, and corrects the proposed type.
        await Json(await gest.PostAsJsonAsync($"/api/discovery/staging/{a1}/reconcile", new { action = "update", targetCiId = Id(server) }));
        // Ignoring the asset rejects its proposals.
        await Json(await gest.PostAsync($"/api/discovery/staging/{a2}/ignore", null));
        await using (var db = api.Database())
        {
            var decided = await db.Proposals.AsNoTracking().Where(p => p.TargetType == "asset" && (p.TargetId == a1 || p.TargetId == a2))
                .OrderBy(p => p.Id).ToListAsync();
            Assert.Equal([("matchedCiId", "Accepted", Id(server).ToString()), ("ciType", "Corrected", null), ("ciType", "Rejected", null)],
                decided.Select(p => (p.Field, p.Status, p.FinalValue)));
        }

        // A task without the option: nothing is handed to the container.
        await Json(await admin.PutAsJsonAsync($"/api/discovery/jobs/{Id(job)}", new
        {
            name = $"Balayage {tag}", scanType = "IpSweep", targetRange = "10.61.0.0/28", frequencyHours = 0, perimeterId = perimeter, assistedCmdb = false,
        }));
        Assert.Equal(0, JsonDocument.Parse(await Internal(factory, $"/internal/discovery/staging?job={Id(job)}")).RootElement.GetProperty("assets").GetArrayLength());

        // With the Assisted CMDB switched off, the record no longer has proposals (OPT-04).
        await using (var db = api.Database()) await db.OptionalFeatures.ExecuteDeleteAsync();
        using var off = Factory();
        Assert.Equal(HttpStatusCode.NotFound, (await As(off, manager, "User").GetAsync($"/api/discovery/staging/{other}/proposals")).StatusCode);
    }

    /// <summary>Delivery of a proposal on a staging area asset, by the container (OPT-14).</summary>
    private static async Task<(int Status, string Body)> PropositionActif(WebApplicationFactory<Program> host, int asset, string field, string after,
        string reasons = "Aide au sas.")
    {
        var context = await host.Server.SendAsync(c =>
        {
            c.Request.Method = "POST"; c.Request.Path = "/internal/proposals"; c.Connection.LocalPort = 8081;
            c.Request.Headers.Authorization = $"Bearer {FakeFeaturesContainer.Token}";
            c.Request.ContentType = "application/json";
            c.Request.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new
            {
                feature = FeatureCatalog.AssistedCmdb, targetType = "asset", targetId = asset, field, after, reasons,
                cited = Array.Empty<object>(), confidence = (double?)null,
            }));
        });
        return (context.Response.StatusCode, await new StreamReader(context.Response.Body).ReadToEndAsync());
    }
}
