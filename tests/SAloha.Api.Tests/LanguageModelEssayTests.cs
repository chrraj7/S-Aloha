using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Tests;

/// <summary>Fake container that answers the language model trial (OPT-26) with an adjustable trace.</summary>
public sealed class FakeEssayContainer : IAsyncLifetime
{
    private WebApplication app = null!;
    public string Url { get; private set; } = "";
    public readonly ConcurrentQueue<(string Authorization, JsonElement Body)> Received = new();
    public volatile string Outcome = LanguageModelCall.Valid;
    public volatile string? Error;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        app = builder.Build();
        app.MapPost("/language-model/test", async (HttpContext c) =>
        {
            Received.Enqueue((c.Request.Headers.Authorization.ToString(), await JsonSerializer.DeserializeAsync<JsonElement>(c.Request.Body)));
            return Results.Json(new
            {
                call = new
                {
                    feature = LanguageModelCall.EssayFeature, task = LanguageModelCall.EssayTask, model = "qwen2.5:7b", location = "On-premises",
                    promptVersion = "1", inputHash = new string('a', 64), durationMs = 840, outcome = Outcome, attempts = 1, rejected = 0, error = Error,
                },
            });
        });
        await app.StartAsync();
        Url = app.Urls.Single();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();
}

/// <summary>Language model trial (OPT-26), call traces and counters (OPT-27).</summary>
[Collection("api-fonctionnalites")]
public class LanguageModelEssayTests(ApiFixture api, FakeEssayContainer container) : IClassFixture<FakeEssayContainer>, IAsyncLifetime
{
    private const string Path = "/api/admin/settings/language-model";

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
        await db.LanguageModelCalls.ExecuteDeleteAsync();
        await db.LanguageModelSettings.ExecuteDeleteAsync();
        await db.OptionalFeatures.ExecuteDeleteAsync();
        container.Received.Clear();
        (container.Outcome, container.Error) = (LanguageModelCall.Valid, null);
    }

    private WebApplicationFactory<Program> Factory(string? featuresUrl) => new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
        .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
        .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "S-Aloha")
        .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
        .UseSetting("Features:Url", featuresUrl ?? "").UseSetting("Features:Token", FakeFeaturesContainer.Token).UseSetting("Features:InternalPort", "8081"));

    private static HttpClient Admin(WebApplicationFactory<Program> factory, string role = "Admin")
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token("hery.rakoto", role));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static object Settings(bool enabled) => new
    {
        enabled, location = "On-premises", url = "http://10.0.0.5:11434/v1", model = "qwen2.5:7b", key = "cle-de-l-essai",
        timeoutSeconds = 30, maxResponseKb = 64,
    };

    [Fact]
    public async Task OPT_26_the_trial_goes_through_the_container_with_the_saved_settings_even_disabled()
    {
        using var factory = Factory(container.Url);
        var admin = Admin(factory);
        // Nothing saved: 400.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{Path}/test", null)).StatusCode);

        // Settings saved but disabled, Assisted CMDB switched off: the trial still goes through.
        await Json(await admin.PutAsJsonAsync(Path, Settings(enabled: false)));
        var ok = await Json(await admin.PostAsync($"{Path}/test", null));
        Assert.True(ok.GetProperty("ok").GetBoolean());
        Assert.Contains("reachable", ok.GetProperty("message").GetString());
        Assert.Equal(840, ok.GetProperty("durationMs").GetInt32());
        var (authorization, body) = Assert.Single(container.Received);
        Assert.Equal($"Bearer {FakeFeaturesContainer.Token}", authorization);
        Assert.Equal(("cle-de-l-essai", "http://10.0.0.5:11434/v1", 30), (body.GetProperty("key").GetString(), body.GetProperty("url").GetString(),
            body.GetProperty("timeoutSeconds").GetInt32()));
        Assert.DoesNotContain("cle-de-l-essai", ok.ToString());

        // Failure of the model: the reason, without a secret; the trial is traced under its name (OPT-27).
        (container.Outcome, container.Error) = (LanguageModelCall.Failed, "Le modèle répond HTTP 500.");
        var failed = await Json(await admin.PostAsync($"{Path}/test", null));
        Assert.False(failed.GetProperty("ok").GetBoolean());
        Assert.Equal("Failure: Le modèle répond HTTP 500.", failed.GetProperty("message").GetString());
        await using (var db = api.Database())
            Assert.Equal([LanguageModelCall.Valid, LanguageModelCall.Failed], await db.LanguageModelCalls.AsNoTracking()
                .Where(c => c.Feature == LanguageModelCall.EssayFeature && c.Task == LanguageModelCall.EssayTask).OrderBy(c => c.Id).Select(c => c.Outcome).ToListAsync());

        // Out-of-contract answer (unknown outcome): the reason is stated in English.
        container.Outcome = "Bogus";
        var bogus = await Json(await admin.PostAsync($"{Path}/test", null));
        Assert.Equal("Features container unreachable or out of contract: unreadable response.", bogus.GetProperty("message").GetString());
        container.Outcome = LanguageModelCall.Valid;

        // Container missing: the message says so; the trial stays with the Admin.
        using var without = Factory(null);
        var down = await Json(await Admin(without).PostAsync($"{Path}/test", null));
        Assert.False(down.GetProperty("ok").GetBoolean());
        Assert.Contains("Features container unreachable", down.GetProperty("message").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await Admin(factory, "Manager").PostAsync($"{Path}/test", null)).StatusCode);
    }

    [Fact]
    public async Task OPT_27_English_edition_the_traces_of_the_trial_go_under_the_name_test()
    {
        // EnglishEssayTask migration: a trace of the trial filed under the old name "essai" takes the English name;
        // a trace of a feature one of whose tasks would bear that name does not move.
        LanguageModelCall Trace(string feature) => new()
        {
            At = DateTime.UtcNow, Feature = feature, Task = "essai", Model = "qwen2.5:7b", Location = "On-premises", PromptVersion = "1",
            InputHash = new string('0', 64), DurationMs = 10, Outcome = LanguageModelCall.Valid, Attempts = 1,
        };
        var (essay, other) = (Trace(LanguageModelCall.EssayFeature), Trace(FeatureCatalog.AssistedCmdb));
        await using (var db = api.Database())
        {
            db.LanguageModelCalls.AddRange(essay, other);
            await db.SaveChangesAsync();
        }
        try
        {
            await using (var db = api.Database())
                foreach (var op in new SAloha.Api.Core.Data.Migrations.EnglishEssayTask().UpOperations
                    .OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
                    await db.Database.ExecuteSqlRawAsync(op.Sql);
            await using (var db = api.Database())
            {
                var tasks = await db.LanguageModelCalls.AsNoTracking().Where(c => c.Id == essay.Id || c.Id == other.Id)
                    .ToDictionaryAsync(c => c.Id, c => c.Task);
                Assert.Equal(("test", "essai"), (tasks[essay.Id], tasks[other.Id]));
                Assert.Equal("test", LanguageModelCall.EssayTask);
            }
        }
        finally
        {
            // The other tests of the class count the traces: these do not stay for them.
            await using var db = api.Database();
            await db.LanguageModelCalls.Where(c => c.Id == essay.Id || c.Id == other.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task OPT_27_the_page_draws_its_counters_from_the_traces_kept_90_days()
    {
        await using (var db = api.Database())
        {
            LanguageModelCall Trace(string outcome, int ms, int rejected = 0, int daysAgo = 0) => new()
            {
                At = DateTime.UtcNow.AddDays(-daysAgo), Feature = FeatureCatalog.AssistedCmdb, Task = "proprietaire", Model = "qwen2.5:7b",
                Location = "On-premises", PromptVersion = "1", InputHash = new string('0', 64), DurationMs = ms, Outcome = outcome,
                Attempts = rejected + 1, Rejected = rejected,
            };
            db.LanguageModelCalls.AddRange(Trace(LanguageModelCall.Valid, 1000), Trace(LanguageModelCall.Valid, 3000),
                Trace(LanguageModelCall.NonConforming, 5000, rejected: 2), Trace(LanguageModelCall.Valid, 9000, daysAgo: 40),
                Trace(LanguageModelCall.Failed, 100, daysAgo: 91));
            await db.SaveChangesAsync();
        }
        using var factory = Factory(container.Url);
        var usage = await Json(await Admin(factory).GetAsync($"{Path}/usage?days=30"));
        var rows = usage.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal([LanguageModelCall.Valid, LanguageModelCall.NonConforming], rows.Select(r => r.GetProperty("outcome").GetString()));
        var valid = rows[0];
        Assert.Equal((FeatureCatalog.AssistedCmdb, 2, 2000), (valid.GetProperty("feature").GetString(), valid.GetProperty("count").GetInt32(),
            valid.GetProperty("averageMs").GetInt32()));
        Assert.Equal(2, rows[1].GetProperty("rejected").GetInt32());
        // The period is bounded to 90 days; the 40-day trace falls within it.
        var wide = await Json(await Admin(factory).GetAsync($"{Path}/usage?days=365"));
        Assert.Equal(90, wide.GetProperty("days").GetInt32());
        Assert.Equal(3, wide.GetProperty("rows").EnumerateArray().Single(r => r.GetProperty("outcome").GetString() == LanguageModelCall.Valid)
            .GetProperty("count").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await Admin(factory, "Manager").GetAsync($"{Path}/usage")).StatusCode);

        // Daily purge: older than 90 days, deleted; the others stay. The host's purge service may have run
        // first, at its start-up: only the final state counts.
        await using (var db = api.Database())
        {
            await FeatureEventsRetention.PurgeCallsAsync(db, 90);
            var left = await db.LanguageModelCalls.AsNoTracking().Select(c => c.At).ToListAsync();
            Assert.Equal(4, left.Count);
            Assert.All(left, at => Assert.True(at > DateTime.UtcNow.AddDays(-90)));
        }
    }
}
