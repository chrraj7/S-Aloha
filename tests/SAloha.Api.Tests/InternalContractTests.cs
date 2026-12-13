using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Tests;

/// <summary>Contract between the API and the features container: internal port, token, event feed (OPT-10 to OPT-12).</summary>
[Collection("api-fonctionnalites")]
public class InternalContractTests(ApiFixture api, FakeFeaturesContainer container) : IClassFixture<FakeFeaturesContainer>, IAsyncLifetime
{
    private const int InternalPort = 8081;

    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        await ResetAsync();
    }

    public Task DisposeAsync() => ResetAsync();

    private async Task ResetAsync()
    {
        container.Up = true;
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    private WebApplicationFactory<Program> Factory(string token = FakeFeaturesContainer.Token) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
            .UseSetting("Jwt:Key", ApiFixture.JwtKey)
            .UseSetting("Jwt:Issuer", "S-Aloha")
            .UseSetting("Discovery:IntervalMinutes", "0")
            .UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
            .UseSetting("Features:Url", container.Url)
            .UseSetting("Features:Token", token)
            .UseSetting("Features:InternalPort", InternalPort.ToString()));

    private static HttpClient Admin(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token("hery.rakoto", "Admin"));
        return client;
    }

    /// <summary>Request received on the internal port (the test server opens no socket: the port is set on the connection).</summary>
    private static async Task<(int Status, JsonElement? Body)> Internal(WebApplicationFactory<Program> factory, string path, string? bearer)
    {
        var uri = new Uri("http://api" + path);
        var context = await factory.Server.SendAsync(c =>
        {
            c.Request.Method = "GET";
            c.Request.Path = uri.AbsolutePath;
            c.Request.QueryString = new QueryString(uri.Query);
            c.Connection.LocalPort = InternalPort;
            if (bearer is not null) c.Request.Headers.Authorization = $"Bearer {bearer}";
        });
        var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context.Response.StatusCode, text.StartsWith('{') ? JsonDocument.Parse(text).RootElement : null);
    }

    private static async Task Enable(HttpClient admin, string key)
    {
        var res = await admin.PutAsJsonAsync($"/api/admin/features/{key}", new { enabled = true });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
    }

    private static List<JsonElement> Events(JsonElement body) => body.GetProperty("events").EnumerateArray().ToList();

    [Fact]
    public async Task OPT_11_the_internal_routes_exist_only_on_the_internal_port()
    {
        using var factory = Factory();
        var admin = Admin(factory);
        // Public port: the internal route does not exist, even with the right token.
        var outside = new HttpRequestMessage(HttpMethod.Get, "/internal/events");
        outside.Headers.Authorization = new AuthenticationHeaderValue("Bearer", FakeFeaturesContainer.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().SendAsync(outside)).StatusCode);
        // Internal port: nothing but the internal routes and the probes.
        Assert.Equal(404, (await Internal(factory, "/api/incidents", FakeFeaturesContainer.Token)).Status);
        Assert.Equal(200, (await Internal(factory, "/health/live", null)).Status);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/features")).StatusCode);
    }

    [Fact]
    public async Task OPT_10_the_container_token_is_required_and_opens_only_the_enabled_features()
    {
        using var factory = Factory();
        Assert.Equal(401, (await Internal(factory, "/internal/events", null)).Status);
        Assert.Equal(401, (await Internal(factory, "/internal/events", "jeton-faux-mais-assez-long-0123456789")).Status);
        // A user token (JWT) is not a container token.
        Assert.Equal(401, (await Internal(factory, "/internal/events", ApiFixture.Token("hery.rakoto", "Admin"))).Status);
        // Right token, no feature enabled: nothing to read (OPT-04).
        Assert.Equal(403, (await Internal(factory, "/internal/events", FakeFeaturesContainer.Token)).Status);
        await Enable(Admin(factory), FeatureCatalog.AssistedTriage);
        Assert.Equal(200, (await Internal(factory, "/internal/events", FakeFeaturesContainer.Token)).Status);

        // Configured token too short (fewer than 32 characters): refused, even presented as is.
        using var weak = Factory("court");
        Assert.Equal(401, (await Internal(weak, "/internal/events", "court")).Status);
    }

    [Fact]
    public async Task OPT_12_the_feed_carries_the_events_of_the_enabled_features_with_a_cursor()
    {
        using var factory = Factory();
        var admin = Admin(factory);
        await Enable(admin, FeatureCatalog.AssistedTriage);
        var (_, start) = await Internal(factory, "/internal/events?after=0", FakeFeaturesContainer.Token);
        var cursor = start!.Value.GetProperty("next").GetInt64();
        while (Events((await Internal(factory, $"/internal/events?after={cursor}", FakeFeaturesContainer.Token)).Body!.Value) is { Count: > 0 } more)
            cursor = more[^1].GetProperty("id").GetInt64();

        var created = await admin.PostAsJsonAsync("/api/incidents", new { title = "Fil des fonctionnalités", impact = "Low", urgency = "Low" });
        var incident = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement;
        var id = incident.GetProperty("id").GetInt32();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.Incidents.SingleAsync(i => i.Id == id);
            row.Urgency = "Medium";
            await db.SaveChangesAsync();
            (row.Status, row.Resolution, row.ResolutionCode, row.ResolvedAt) = ("Resolved", "Redémarrage du service", "Resolved", DateTime.UtcNow);
            await db.SaveChangesAsync();
        }
        // Assisted CMDB switched off: a created CI writes nothing.
        Assert.True((await admin.PostAsJsonAsync("/api/configuration-items", new
        {
            title = "fil-srv", ciType = "Server", environment = "Production",
            ownerType = "User", ownerId = "hery.rakoto", ownerDisplayName = "Hery Rakoto"
        })).IsSuccessStatusCode);

        var (status, body) = await Internal(factory, $"/internal/events?after={cursor}", FakeFeaturesContainer.Token);
        Assert.Equal(200, status);
        var events = Events(body!.Value);
        Assert.Equal(["incident.created", "incident.updated", "incident.resolved"], events.Select(e => e.GetProperty("type").GetString()).ToList());
        Assert.All(events, e => Assert.Equal(id, e.GetProperty("entityId").GetInt32()));
        Assert.All(events, e => Assert.Equal(incident.GetProperty("perimeterId").GetInt32(), e.GetProperty("perimeterId").GetInt32()));
        Assert.Equal(events[^1].GetProperty("id").GetInt64(), body.Value.GetProperty("next").GetInt64());
        Assert.False(body.Value.GetProperty("gap").GetBoolean());
        // The cursor moved forward: nothing more.
        var (_, after) = await Internal(factory, $"/internal/events?after={body.Value.GetProperty("next").GetInt64()}", FakeFeaturesContainer.Token);
        Assert.Empty(Events(after!.Value));

        await using var check = api.Database();
        Assert.False(await check.FeatureEvents.AnyAsync(e => e.Id > cursor && e.Type.StartsWith("ci.")));
    }

    [Fact]
    public async Task OPT_12_without_a_feature_that_reads_it_nothing_is_written()
    {
        using var factory = Factory();
        await using var db = api.Database();
        var before = await db.FeatureEvents.CountAsync();
        Assert.True((await Admin(factory).PostAsJsonAsync("/api/incidents",
            new { title = "Aucune fonctionnalité activée", impact = "Low", urgency = "Low" })).IsSuccessStatusCode);
        Assert.Equal(before, await db.FeatureEvents.CountAsync());
    }

    [Fact]
    public async Task OPT_12_the_feed_keeps_7_days_and_flags_a_lag_that_lost_events()
    {
        using var factory = Factory();
        await Enable(Admin(factory), FeatureCatalog.AssistedTriage);
        await using var db = api.Database();
        // Feed emptied, then six old events and two recent ones, in time order (the identifiers grow with it).
        await db.FeatureEvents.ExecuteDeleteAsync();
        var rows = Enumerable.Range(0, 8).Select(i => new FeatureEvent
        {
            Type = FeatureEventSources.IncidentUpdated, EntityType = "incident", EntityId = 1, At = DateTime.UtcNow.AddDays(i < 6 ? -8 : 0)
        }).ToList();
        foreach (var row in rows) { db.FeatureEvents.Add(row); await db.SaveChangesAsync(); }
        Assert.Equal(6, await FeatureEventsRetention.PurgeAsync(db, 7));
        Assert.False(await db.FeatureEvents.AnyAsync(e => e.At < DateTime.UtcNow.AddDays(-7)));

        // A cursor older than the purged events: the container must start again from a complete state.
        var (_, late) = await Internal(factory, $"/internal/events?after={rows[0].Id}", FakeFeaturesContainer.Token);
        Assert.True(late!.Value.GetProperty("gap").GetBoolean());
        var (_, fresh) = await Internal(factory, $"/internal/events?after={rows[5].Id}", FakeFeaturesContainer.Token);
        Assert.False(fresh!.Value.GetProperty("gap").GetBoolean());
        Assert.Equal([rows[6].Id, rows[7].Id], Events(fresh.Value).Select(e => e.GetProperty("id").GetInt64()).ToList());
    }
}
