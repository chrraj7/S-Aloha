using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace SAloha.Api.Tests;

/// <summary>
/// S3 (#122): CORS limited to the origins of `Cors:AllowedOrigins`. The collection's API
/// accepts none; this one, on the same database, accepts one.
/// </summary>
[Collection("api")]
public sealed class CorsTests(ApiFixture api) : IDisposable
{
    private const string Allowed = "https://frontend.example";

    private readonly WebApplicationFactory<Program> _factory = Factory(api, Allowed);

    private static WebApplicationFactory<Program> Factory(ApiFixture api, string origin) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
            .UseSetting("Jwt:Key", ApiFixture.JwtKey)
            .UseSetting("Jwt:Issuer", "S-Aloha")
            .UseSetting("Discovery:IntervalMinutes", "0")
            .UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
            .UseSetting("Cors:AllowedOrigins:0", origin));

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> Preflight(HttpClient client, string origin)
    {
        var req = new HttpRequestMessage(HttpMethod.Options, "/api/incidents");
        req.Headers.Add("Origin", origin);
        req.Headers.Add("Access-Control-Request-Method", "POST");
        return client.SendAsync(req);
    }

    [Fact]
    public async Task S3_a_listed_origin_receives_the_authorisation()
    {
        var res = await Preflight(_factory.CreateClient(), Allowed);
        Assert.Equal(Allowed, Assert.Single(res.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task S3_an_origin_configured_with_a_trailing_slash_is_accepted()
    {
        // #239: the Origin header never has a trailing slash; the configured value loses it.
        using var factory = Factory(api, Allowed + "/");
        var res = await Preflight(factory.CreateClient(), Allowed);
        Assert.Equal(Allowed, Assert.Single(res.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Theory]
    [InlineData("https://ailleurs.example")]
    [InlineData("https://frontend.example.evil")]
    public async Task S3_an_unlisted_origin_does_not_receive_it(string origin)
    {
        Assert.False((await Preflight(_factory.CreateClient(), origin)).Headers.Contains("Access-Control-Allow-Origin"));
        // Simple request too: no header, the browser blocks reading the response.
        var get = new HttpRequestMessage(HttpMethod.Get, "/api/incidents");
        get.Headers.Add("Origin", origin);
        Assert.False((await api.Client("User", "s3.user").SendAsync(get)).Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task S3_without_a_setting_no_external_origin()
    {
        // The collection's API keeps the default: empty list.
        var res = await Preflight(api.AnonymousClient(), Allowed);
        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
