using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using SAloha.Features.Host;

namespace SAloha.Features.Tests;

/// <summary>Host of the "features" container: container token (OPT-10), health check (OPT-01).</summary>
public class ContainerHostTests
{
    private const string Token = "jeton-du-conteneur-de-test-0123456789";   // 32 characters at least

    private sealed class FakeFeature(string key) : IContainerFeature
    {
        public string Key { get; } = key;
    }

    private static WebApplicationFactory<Program> Factory(string? token, string environment = "Production", bool allowSample = false,
        params string[] features) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment(environment);
            b.UseSetting("Features:Token", token ?? "");
            b.UseSetting("Security:AllowSampleSecrets", allowSample ? "true" : "false");
            b.ConfigureServices(s =>
            {
                foreach (var key in features) s.AddSingleton<IContainerFeature>(new FakeFeature(key));
            });
        });

    private static Task<HttpResponseMessage> Health(WebApplicationFactory<Program> factory, string? bearer)
    {
        var client = factory.CreateClient();
        if (bearer is not null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return client.GetAsync("/health");
    }

    [Fact]
    public async Task OPT_01_the_health_check_returns_the_version_and_the_declared_features()
    {
        // Reachable, token recognised; assisted ticket triage, the Assisted CMDB and assisted drafting are declared by their key,
        // the one of the API's catalogue.
        using (var host = Factory(Token))
        {
            var res = await Health(host, Token);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            var body = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement;
            Assert.False(string.IsNullOrEmpty(body.GetProperty("version").GetString()));
            Assert.DoesNotContain("+", body.GetProperty("version").GetString());
            Assert.Equal(["assisted-ticket-triage", "assisted-cmdb", "assisted-drafting"], body.GetProperty("features").EnumerateArray().Select(e => e.GetString()));
            // The state of triage: its index of open incidents, not built yet at start-up (TRI-06).
            var triage = body.GetProperty("status").GetProperty("assisted-ticket-triage");
            Assert.Equal((false, 0), (triage.GetProperty("indexBuilt").GetBoolean(), triage.GetProperty("openIncidents").GetInt32()));
        }
        // One more feature is added to the list; a key registered twice appears only once.
        using var withMore = Factory(Token, features: ["fonctionnalite-future", "assisted-ticket-triage"]);
        var declared = JsonDocument.Parse(await (await Health(withMore, Token)).Content.ReadAsStringAsync()).RootElement.GetProperty("features");
        Assert.Equal(["assisted-ticket-triage", "assisted-cmdb", "assisted-drafting", "fonctionnalite-future"], declared.EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task OPT_10_without_the_right_token_nothing_answers()
    {
        using var factory = Factory(Token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Health(factory, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Health(factory, Token + "x")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Health(factory, Token[..^1])).StatusCode);
        // Unknown route: 401 too, the token comes before everything.
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/internal/events")).StatusCode);
    }

    [Fact]
    public async Task OPT_10_a_missing_or_too_short_token_opens_nothing()
    {
        using (var none = Factory(null))
            Assert.Equal(HttpStatusCode.Unauthorized, (await Health(none, "")).StatusCode);
        const string court = "jeton-de-31-caracteres-01234567";
        Assert.Equal(31, court.Length);
        using var tooShort = Factory(court);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Health(tooShort, court)).StatusCode);
    }

    [Fact]
    public async Task OPT_10_the_sample_token_is_refused_outside_demonstration()
    {
        static IConfiguration Config(string token, bool allow) => new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Features:Token"] = token, ["Security:AllowSampleSecrets"] = allow ? "true" : null }).Build();
        static HostingEnvironment Env(string name) => new() { EnvironmentName = name };

        var refused = Assert.Throws<InvalidOperationException>(() =>
            ContainerHost.CheckToken(Config(ContainerHost.SampleToken, false), Env("Production"), NullLogger.Instance));
        Assert.Contains("Startup refused", refused.Message);
        Assert.Contains("docs/reference/security.md", refused.Message);   // the security page, under its English name
        Assert.DoesNotContain(ContainerHost.SampleToken, refused.Message);   // the message names the setting, not its value
        ContainerHost.CheckToken(Config(ContainerHost.SampleToken, true), Env("Production"), NullLogger.Instance);   // demonstration
        ContainerHost.CheckToken(Config(ContainerHost.SampleToken, false), Env("Development"), NullLogger.Instance);   // development workstation
        ContainerHost.CheckToken(Config(Token, false), Env("Production"), NullLogger.Instance);

        // On the real start-up of the host: refused without demonstration mode, served with it.
        using (var production = Factory(ContainerHost.SampleToken))
            Assert.Contains("Features:Token", Assert.ThrowsAny<Exception>(() => production.CreateClient()).ToString());
        using var demo = Factory(ContainerHost.SampleToken, allowSample: true);
        Assert.Equal(HttpStatusCode.OK, (await Health(demo, ContainerHost.SampleToken)).StatusCode);
    }

    [Fact]
    public void OPT_10_the_sample_token_is_the_one_the_demonstration_gives_the_container()
    {
        // The tests run from bin/…: we go up to the root of the repository.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "docker-compose.demo.yml"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var demo = File.ReadAllText(Path.Combine(dir.FullName, "docker-compose.demo.yml"));
        Assert.Contains($"Features__Token: \"{ContainerHost.SampleToken}\"", demo);
        Assert.Contains("Security__AllowSampleSecrets: \"true\"", demo[demo.IndexOf("\n  features:", StringComparison.Ordinal)..]);
    }
}
