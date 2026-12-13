using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SAloha.Api.Core.Auth;
using SAloha.Api.Core.Features;

namespace SAloha.Api.Tests;

/// <summary>Personal access tokens of the MCP server, API side (MCP-03, MCP-04, MCP-09).</summary>
[Collection("api")]
public class PersonalTokensTests(ApiFixture api)
{
    /// <summary>Feature guard driven by the test, without the 30 s delay of the real one.</summary>
    private sealed class SwitchGate : IFeatureGate
    {
        public bool On = true;
        public Task<IReadOnlySet<string>> EnabledAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlySet<string>>(On ? new HashSet<string> { FeatureCatalog.McpServer } : new HashSet<string>());
        public Task<bool> IsEnabledAsync(string key, CancellationToken ct = default) => Task.FromResult(On && key == FeatureCatalog.McpServer);
        public void Invalidate() { }
    }

    /// <summary>Directory driven by the test: current role, removed account, unreachable directory.</summary>
    private sealed class SwitchDirectory : IUserDirectory
    {
        public DirectoryAccount? Account = new("User", []);
        public bool Down;
        public Task<DirectoryAccount?> FindAsync(string username) =>
            Down ? throw new DirectoryUnavailableException("Annuaire injoignable (test)") : Task.FromResult(Account);
    }

    private readonly SwitchGate gate = new();
    private readonly SwitchDirectory directory = new();

    private WebApplicationFactory<Program> Factory()
    {
        _ = api.Client();   // the shared host has applied the migrations
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", api.Database().Database.GetConnectionString())
            .UseSetting("Jwt:Key", ApiFixture.JwtKey).UseSetting("Jwt:Issuer", "S-Aloha")
            .UseSetting("Discovery:IntervalMinutes", "0").UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
            .ConfigureTestServices(s =>
            {
                s.RemoveAll<IFeatureGate>(); s.AddSingleton<IFeatureGate>(gate);
                s.RemoveAll<IUserDirectory>(); s.AddSingleton<IUserDirectory>(directory);
            }));
    }

    private static HttpClient As(WebApplicationFactory<Program> f, string bearer)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private async Task Age(int id)
    {
        await using var db = api.Database();
        var t = await db.PersonalTokens.SingleAsync(x => x.Id == id);
        t.CheckedAt = DateTime.UtcNow.AddMinutes(-6);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task MCP_03_a_personal_token_is_created_once_only_reads_and_can_be_revoked()
    {
        await using var f = Factory();
        var user = As(f, ApiFixture.Token("tech.mcp03", "User"));
        Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsJsonAsync("/api/me/tokens", new { name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsJsonAsync("/api/me/tokens", new { name = "Publisher", days = 91 })).StatusCode);
        var created = await Json(await user.PostAsJsonAsync("/api/me/tokens", new { name = "Publisher" }));
        var secret = created.GetProperty("secret").GetString()!;
        var id = created.GetProperty("token").GetProperty("id").GetInt32();
        Assert.StartsWith(PersonalTokens.Prefix, secret);
        var expires = created.GetProperty("token").GetProperty("expiresAt").GetDateTime();
        Assert.InRange(expires, DateTime.UtcNow.AddDays(29.9), DateTime.UtcNow.AddDays(30.1));   // 30 days by default

        // Shown only once; only the hash is kept.
        Assert.DoesNotContain(secret, await (await user.GetAsync("/api/me/tokens")).Content.ReadAsStringAsync());
        await using (var db = api.Database())
            Assert.Equal(PersonalTokens.HashOf(secret), (await db.PersonalTokens.SingleAsync(x => x.Id == id)).Hash);

        // Read-only: GET goes through in the holder's name, PUT is refused.
        var token = As(f, secret);
        Assert.Single((await Json(await token.GetAsync("/api/me/tokens"))).EnumerateArray());
        Assert.Equal(HttpStatusCode.Unauthorized, (await token.PutAsJsonAsync("/api/incidents/1", new { title = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await token.PostAsJsonAsync("/api/me/tokens", new { name = "Jeton par jeton" })).StatusCode);
        await using (var db = api.Database())
            Assert.NotNull((await db.PersonalTokens.SingleAsync(x => x.Id == id)).LastUsedAt);   // MCP-09

        // 5 active tokens at most.
        for (var i = 2; i <= PersonalTokens.MaxActive; i++) await Json(await user.PostAsJsonAsync("/api/me/tokens", new { name = $"Client {i}", days = 1 }));
        Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsJsonAsync("/api/me/tokens", new { name = "Sixième" })).StatusCode);

        // Revocation: not another account's (not found), the holder's and the Admin's.
        Assert.Equal(HttpStatusCode.NotFound, (await As(f, ApiFixture.Token("autre.mcp03", "User")).DeleteAsync($"/api/me/tokens/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.DeleteAsync($"/api/me/tokens/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await token.GetAsync("/api/me/tokens")).StatusCode);
        var admin = As(f, ApiFixture.Token("admin.mcp03", "Admin"));
        var other = (await Json(await admin.GetAsync("/api/admin/tokens"))).EnumerateArray()
            .First(t => t.GetProperty("username").GetString() == "tech.mcp03").GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/tokens/{other}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/tokens")).StatusCode);

        // Feature switched off: the routes do not exist, the tokens are refused.
        var spare = (await Json(await user.GetAsync("/api/me/tokens"))).EnumerateArray().Count();
        gate.On = false;
        Assert.Equal(HttpStatusCode.NotFound, (await user.GetAsync("/api/me/tokens")).StatusCode);
        Assert.Equal(PersonalTokens.MaxActive - 2, spare);
    }

    [Fact]
    public async Task MCP_01_MCP_09_the_presented_token_is_recognised_for_the_mcp_container()
    {
        await using var f = Factory();
        var user = As(f, ApiFixture.Token("tech.mcp01", "User"));
        var created = await Json(await user.PostAsJsonAsync("/api/me/tokens", new { name = "Assistant" }));
        var secret = created.GetProperty("secret").GetString()!;
        var id = created.GetProperty("token").GetProperty("id").GetInt32();

        // The presented token, and only it: its identifier and its holder (MCP-09), never the token itself.
        var current = await Json(await As(f, secret).GetAsync("/api/me/tokens/current"));
        Assert.Equal((id, "tech.mcp01", "Assistant"),
            (current.GetProperty("id").GetInt32(), current.GetProperty("username").GetString(), current.GetProperty("name").GetString()));
        Assert.DoesNotContain(secret, current.GetRawText());

        // Without a personal token (none, or a session token): 401, with the expected scheme.
        var none = await f.CreateClient().GetAsync("/api/me/tokens/current");
        Assert.Equal(HttpStatusCode.Unauthorized, none.StatusCode);
        Assert.Equal("Bearer", none.Headers.WwwAuthenticate.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/me/tokens/current")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await As(f, PersonalTokens.Prefix + "inconnu").GetAsync("/api/me/tokens/current")).StatusCode);

        // Directory unreachable on the re-read: 503, as on any route.
        await Age(id);
        directory.Down = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await As(f, secret).GetAsync("/api/me/tokens/current")).StatusCode);
        directory.Down = false;

        // MCP-01: MCP server switched off, the route does not exist, whether the token is presented or not.
        gate.On = false;
        Assert.Equal(HttpStatusCode.NotFound, (await As(f, secret).GetAsync("/api/me/tokens/current")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.CreateClient().GetAsync("/api/me/tokens/current")).StatusCode);
        gate.On = true;

        // Revoked: refused at the next call.
        Assert.Equal(HttpStatusCode.NoContent, (await user.DeleteAsync($"/api/me/tokens/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await As(f, secret).GetAsync("/api/me/tokens/current")).StatusCode);
    }

    [Fact]
    public async Task MCP_04_the_identity_of_a_token_is_read_again_in_the_directory()
    {
        await using var f = Factory();
        var user = As(f, ApiFixture.Token("tech.mcp04", "User"));
        var secret = (await Json(await user.PostAsJsonAsync("/api/me/tokens", new { name = "Assistant" }))).GetProperty("secret").GetString()!;
        var id = (await Json(await user.GetAsync("/api/me/tokens"))).EnumerateArray().Single().GetProperty("id").GetInt32();
        var token = As(f, secret);
        Assert.Equal(HttpStatusCode.Forbidden, (await token.GetAsync("/api/admin/tokens")).StatusCode);   // User in the directory

        // The role is the current one, read again beyond 5 minutes, never the one at creation.
        directory.Account = new DirectoryAccount("Admin", []);
        Assert.Equal(HttpStatusCode.Forbidden, (await token.GetAsync("/api/admin/tokens")).StatusCode);   // not read again yet
        await Age(id);
        Assert.Equal(HttpStatusCode.OK, (await token.GetAsync("/api/admin/tokens")).StatusCode);

        // Directory unreachable: 503; account removed from the role groups: 401.
        await Age(id);
        directory.Down = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await token.GetAsync("/api/me/tokens")).StatusCode);
        directory.Down = false;
        directory.Account = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await token.GetAsync("/api/me/tokens")).StatusCode);

        // MCP server switched off: the token is refused.
        directory.Account = new DirectoryAccount("User", []);
        gate.On = false;
        Assert.Equal(HttpStatusCode.Unauthorized, (await token.GetAsync("/api/me/tokens")).StatusCode);
    }
}
