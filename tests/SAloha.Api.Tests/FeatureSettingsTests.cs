using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Tests;

/// <summary>Assisted triage settings (TRI-13): bounds, audit log (OPT-07), internal reading by the container.</summary>
[Collection("api-fonctionnalites")]
public class FeatureSettingsTests(ApiFixture api) : IAsyncLifetime
{
    private const string Path = $"/api/admin/features/{FeatureCatalog.AssistedTriage}/settings";

    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await ResetAsync();
    }

    public Task DisposeAsync() => ResetAsync();

    private async Task ResetAsync(bool enabled = false)
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
        if (enabled) db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedTriage, Enabled = true, UpdatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static object Settings(int neighbours = 10, int minVoters = 3, int minSharePercent = 50, int window = 60, int outage = 3,
        double similarity = 0.60, bool group = true) => new
        {
            neighbours, minVoters, minSharePercent, correlationWindowMinutes = window, outageThreshold = outage, correlationMinSimilarity = similarity,
            suggestCategory = true, suggestService = true, suggestGroup = group, suggestImpact = true, suggestOutage = true,
        };

    [Fact]
    public async Task TRI_13_the_default_settings_can_be_changed_and_each_change_is_traced()
    {
        var admin = api.Client();
        var defaults = await Json(await admin.GetAsync(Path));
        Assert.Equal((10, 3, 50, 60, 3), (defaults.GetProperty("neighbours").GetInt32(), defaults.GetProperty("minVoters").GetInt32(),
            defaults.GetProperty("minSharePercent").GetInt32(), defaults.GetProperty("correlationWindowMinutes").GetInt32(),
            defaults.GetProperty("outageThreshold").GetInt32()));
        Assert.Equal(0.60, defaults.GetProperty("correlationMinSimilarity").GetDouble(), 3);
        Assert.True(defaults.GetProperty("suggestGroup").GetBoolean());

        long last;
        await using (var db = api.Database()) last = await db.AuditEntries.MaxAsync(a => (long?)a.Id) ?? 0;
        await Json(await admin.PutAsJsonAsync(Path, Settings(neighbours: 15, group: false)));
        await using (var db = api.Database())
        {
            var lines = await db.AuditEntries.AsNoTracking().Where(a => a.Id > last).OrderBy(a => a.Id).ToListAsync();
            Assert.Equal([("Assisted ticket triage — Neighbours", "10", "15"), ("Assisted ticket triage — Suggest the group", "yes", "no")],
                lines.Select(a => (a.Field, a.OldValue, a.NewValue)));
            Assert.All(lines, a => Assert.Equal(("setting", "Features"), (a.EntityType, a.Reference)));
            last = lines[^1].Id;
        }
        var saved = await Json(await admin.GetAsync(Path));
        Assert.Equal((15, false), (saved.GetProperty("neighbours").GetInt32(), saved.GetProperty("suggestGroup").GetBoolean()));

        // A request that changes nothing writes nothing (OPT-07).
        await Json(await admin.PutAsJsonAsync(Path, Settings(neighbours: 15, group: false)));
        await using (var db = api.Database()) Assert.False(await db.AuditEntries.AnyAsync(a => a.Id > last));

        // Admin only; a feature without settings, or an unknown one: 404.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.Client("Manager", "lova.rabe").GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/admin/features/{FeatureCatalog.McpServer}/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/admin/features/inconnue/settings", Settings())).StatusCode);
    }

    [Theory]
    [InlineData(4, 3, 50, 60, 3, 0.60, "Neighbours")]
    [InlineData(21, 3, 50, 60, 3, 0.60, "Neighbours")]
    [InlineData(10, 1, 50, 60, 3, 0.60, "Minimum voters")]
    [InlineData(10, 3, 49, 60, 3, 0.60, "Minimum share")]
    [InlineData(10, 3, 50, 241, 3, 0.60, "Correlation window")]
    [InlineData(10, 3, 50, 60, 1, 0.60, "Probable outage threshold")]
    [InlineData(10, 3, 50, 60, 3, 0.96, "Similarity threshold")]
    [InlineData(5, 6, 50, 60, 3, 0.60, "no more than neighbours")]
    public async Task TRI_13_a_setting_out_of_its_bounds_is_refused(int neighbours, int minVoters, int share, int window, int outage, double similarity,
        string expected)
    {
        var res = await api.Client().PutAsJsonAsync(Path, Settings(neighbours, minVoters, share, window, outage, similarity));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains(expected, await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task TRI_13_the_container_reads_the_enabled_triage_settings_on_the_internal_port()
    {
        await Json(await api.Client().PutAsJsonAsync(Path, Settings(window: 120)));
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
            .UseSetting("Jwt:Key", ApiFixture.JwtKey)
            .UseSetting("Jwt:Issuer", "S-Aloha")
            .UseSetting("Discovery:IntervalMinutes", "0")
            .UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
            .UseSetting("Features:Token", FakeFeaturesContainer.Token)
            .UseSetting("Features:InternalPort", "8081"));
        async Task<(int, string)> Read(string? bearer = FakeFeaturesContainer.Token)
        {
            var context = await factory.Server.SendAsync(c =>
            {
                c.Request.Method = "GET";
                c.Request.Path = $"/internal/features/{FeatureCatalog.AssistedTriage}/settings";
                c.Connection.LocalPort = 8081;
                if (bearer is not null) c.Request.Headers.Authorization = $"Bearer {bearer}";
            });
            return (context.Response.StatusCode, await new StreamReader(context.Response.Body).ReadToEndAsync());
        }
        Assert.Equal(401, (await Read(null)).Item1);
        Assert.Equal(403, (await Read()).Item1);   // triage switched off (OPT-04)

        // Triage enabled (the gate reads the database again after 30 s; a fresh factory, at once).
        await using (var db = api.Database())
        {
            var row = await db.OptionalFeatures.SingleAsync(f => f.Key == FeatureCatalog.AssistedTriage);
            row.Enabled = true;
            await db.SaveChangesAsync();
        }
        (factory.Services.GetService(typeof(IFeatureGate)) as IFeatureGate)!.Invalidate();
        var (status, body) = await Read();
        Assert.Equal(200, status);
        Assert.Equal(120, JsonDocument.Parse(body).RootElement.GetProperty("correlationWindowMinutes").GetInt32());
    }
}
