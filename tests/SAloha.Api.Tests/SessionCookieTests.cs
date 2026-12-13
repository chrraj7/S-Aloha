using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>S5 (ADR-0018): token in an HttpOnly cookie, CSRF protection, sign-out.</summary>
[Collection("api")]
public class SessionCookieTests(ApiFixture api)
{
    private static object Incident(string title) => new
    {
        title, description = "d", impact = "Low", urgency = "Low", category = "Test", affectedService = "Test"
    };

    private async Task<(HttpClient Client, HttpResponseMessage Login)> SignIn(string user, bool returnToken = false)
    {
        var client = api.AnonymousClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = user, password = FakeAuthenticator.Password, returnToken });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return (client, login);
    }

    [Fact]
    public async Task S5_sign_in_sets_an_HttpOnly_cookie_and_does_not_return_the_token()
    {
        var (client, login) = await SignIn("s5.user");
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), c => c.StartsWith("saloha_session="));
        Assert.Contains("httponly", cookie.ToLowerInvariant());
        Assert.Contains("samesite=strict", cookie.ToLowerInvariant());
        Assert.Contains("path=/api", cookie.ToLowerInvariant());
        var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement;
        Assert.False(body.TryGetProperty("token", out _));
        Assert.Equal("User", body.GetProperty("role").GetString());

        // The cookie alone is enough to read; the session is found again through /me.
        var me = JsonDocument.Parse(await client.GetStringAsync("/api/auth/me")).RootElement;
        Assert.Equal("s5.user", me.GetProperty("username").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/incidents")).StatusCode);
    }

    [Fact]
    public async Task S5_a_change_by_cookie_requires_the_CSRF_header()
    {
        var (client, _) = await SignIn("s5.csrf");
        var refused = await client.PostAsJsonAsync("/api/incidents", Incident("Sans en-tête"));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Contains("CSRF", await refused.Content.ReadAsStringAsync());

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/incidents") { Content = JsonContent.Create(Incident("Avec en-tête")) };
        request.Headers.Add("X-S-Aloha", "1");
        Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(request)).StatusCode);
        // An API client (Authorization header) is not concerned.
        Assert.Equal(HttpStatusCode.Created, (await api.Client("User", "s5.bearer").PostAsJsonAsync("/api/incidents", Incident("Bearer"))).StatusCode);
    }

    [Fact]
    public async Task S5_sign_out_clears_the_cookie_and_a_script_can_request_the_token()
    {
        var (client, _) = await SignIn("s5.logout");
        var logout = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        logout.Headers.Add("X-S-Aloha", "1");
        var res = await client.SendAsync(logout);
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Contains(res.Headers.GetValues("Set-Cookie"), c => c.StartsWith("saloha_session=;") || c.Contains("expires=Thu, 01 Jan 1970"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        var (_, scripted) = await SignIn("s5.script", returnToken: true);
        var token = JsonDocument.Parse(await scripted.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString();
        var bearer = api.AnonymousClient();
        bearer.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await bearer.GetAsync("/api/auth/me")).StatusCode);
    }
}
