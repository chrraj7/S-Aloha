using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Tests;

/// <summary>Fake container that answers <c>POST /triage/suggest</c> as the test chooses.</summary>
public sealed class FakeSuggestContainer : IAsyncLifetime
{
    public enum Mode { Ok, Slow, Error, Garbage }
    public volatile Mode Behaviour = Mode.Ok;
    public int Calls;
    public volatile string? LastAuthorization, LastBody;
    private WebApplication _app = null!;
    public string Url { get; private set; } = "";

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        _app = builder.Build();
        _app.MapPost("/triage/suggest", async (HttpContext c) =>
        {
            Interlocked.Increment(ref Calls);
            LastAuthorization = c.Request.Headers.Authorization.ToString();
            LastBody = await new StreamReader(c.Request.Body).ReadToEndAsync();
            switch (Behaviour)
            {
                case Mode.Slow:
                    try { await Task.Delay(TimeSpan.FromSeconds(5), c.RequestAborted); } catch (OperationCanceledException) { }
                    return Results.Json(new { category = "Trop tard", votes = 1 });
                case Mode.Error:
                    return Results.StatusCode(500);
                case Mode.Garbage:
                    return Results.Text("<html>pas du JSON</html>", "application/json");
                default:
                    return Results.Json(new { category = "Mail", votes = 7 });
            }
        });
        await _app.StartAsync();
        Url = _app.Urls.Single();
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();
}

/// <summary>Calls from the API to the features container (OPT-16): 2 s at most, empty and logged answer on failure.</summary>
[Collection("api-fonctionnalites")]
public class FeaturesClientTests(ApiFixture api, FakeSuggestContainer container) : IClassFixture<FakeSuggestContainer>, IAsyncLifetime
{
    private sealed record Suggestion(string Category, int Votes);

    /// <summary>Captured log: what the API writes during the call.</summary>
    private sealed class CapturedLogs : ILoggerProvider
    {
        public readonly ConcurrentQueue<string> Lines = new();
        public ILogger CreateLogger(string category) => new Logger(this, category);
        public void Dispose() { }

        private sealed class Logger(CapturedLogs owner, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel level) => true;
            public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> formatter) =>
                owner.Lines.Enqueue($"{level} {category} {formatter(state, ex)} {ex}");
        }
    }

    private readonly CapturedLogs logs = new();

    public async Task InitializeAsync()
    {
        // Starting the API applies the migrations: run alone, this test arrives before them.
        await api.Client().GetAsync("/health/live");
        container.Behaviour = FakeSuggestContainer.Mode.Ok;
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = api.Database();
        await db.OptionalFeatures.ExecuteDeleteAsync();
    }

    private async Task EnableTriageAsync()
    {
        await using var db = api.Database();
        db.OptionalFeatures.Add(new OptionalFeature { Key = FeatureCatalog.AssistedTriage, Enabled = true, UpdatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    private WebApplicationFactory<Program> Factory(string? url) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
            .UseSetting("Jwt:Key", ApiFixture.JwtKey)
            .UseSetting("Jwt:Issuer", "S-Aloha")
            .UseSetting("Discovery:IntervalMinutes", "0")
            .UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
            .UseSetting("Features:Url", url ?? "")
            .UseSetting("Features:Token", FakeFeaturesContainer.Token)
            .ConfigureTestServices(s => s.AddSingleton<ILoggerProvider>(logs)));

    private static async Task<Suggestion?> Suggest(WebApplicationFactory<Program> factory, string feature = FeatureCatalog.AssistedTriage)
    {
        using var scope = factory.Services.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<FeaturesClient>();
        return await client.PostAsync<Suggestion>(feature, "/triage/suggest", new { title = "Outlook muet depuis ce matin" });
    }

    /// <summary>Warning lines of the client, which never carry the token or the entered text.</summary>
    private List<string> Warnings()
    {
        var lines = logs.Lines.Where(l => l.StartsWith("Warning") && l.Contains(nameof(FeaturesClient))).ToList();
        Assert.All(lines, l => Assert.DoesNotContain(FakeFeaturesContainer.Token, l));
        Assert.All(lines, l => Assert.DoesNotContain("Outlook", l));
        return lines;
    }

    [Fact]
    public async Task OPT_16_the_api_calls_the_container_with_its_token_and_returns_its_answer()
    {
        await EnableTriageAsync();
        using var factory = Factory(container.Url);
        var suggestion = await Suggest(factory);
        Assert.Equal(new Suggestion("Mail", 7), suggestion);
        Assert.Equal($"Bearer {FakeFeaturesContainer.Token}", container.LastAuthorization);
        Assert.Contains("\"title\":\"Outlook muet depuis ce matin\"", container.LastBody);
        Assert.Empty(Warnings());
    }

    [Fact]
    public async Task OPT_16_an_exceeded_delay_returns_an_empty_answer_in_2_seconds()
    {
        await EnableTriageAsync();
        container.Behaviour = FakeSuggestContainer.Mode.Slow;
        using var factory = Factory(container.Url);
        _ = factory.Services;   // API start-up outside the measured time
        var watch = Stopwatch.StartNew();
        Assert.Null(await Suggest(factory));
        watch.Stop();
        Assert.InRange(watch.Elapsed, TimeSpan.FromSeconds(1.9), TimeSpan.FromSeconds(3.5));
        Assert.Contains("time limit of 2 s exceeded", Assert.Single(Warnings()));
    }

    [Fact]
    public async Task OPT_16_a_failure_or_a_missing_container_return_a_logged_empty_answer()
    {
        await EnableTriageAsync();
        using (var factory = Factory(container.Url))
        {
            container.Behaviour = FakeSuggestContainer.Mode.Error;
            Assert.Null(await Suggest(factory));
            container.Behaviour = FakeSuggestContainer.Mode.Garbage;
            Assert.Null(await Suggest(factory));
        }
        // Container stopped: nothing listens at its address.
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        using (var stopped = Factory($"http://127.0.0.1:{port}"))
            Assert.Null(await Suggest(stopped));
        // Address not configured.
        using (var unset = Factory(null))
            Assert.Null(await Suggest(unset));

        var warnings = Warnings();
        Assert.Equal(4, warnings.Count);
        Assert.Contains(warnings, w => w.Contains("response 500"));
        Assert.Contains(warnings, w => w.Contains("unreadable response"));
        Assert.Contains(warnings, w => w.Contains("unreachable"));
        Assert.Contains(warnings, w => w.Contains("Features:Url"));
    }

    [Fact]
    public async Task OPT_16_a_switched_off_feature_does_not_call_the_container()
    {
        using var factory = Factory(container.Url);
        var before = container.Calls;
        Assert.Null(await Suggest(factory));
        Assert.Equal(before, container.Calls);
        Assert.Empty(Warnings());
        // The MCP server is not in the features container: this client does not talk to it.
        await Assert.ThrowsAsync<ArgumentException>(() => Suggest(factory, FeatureCatalog.McpServer));
    }
}
