using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SAloha.Api.Tests;

/// <summary>
/// R6: directory unreachable — the test environment points to a domain controller
/// that cannot be found (appsettings: dc01.mondomaine.local). Sign-in answers 503, not "invalid
/// credentials"; the directory search answers 503, not 500.
/// </summary>
[Collection("api")]
public class DirectoryUnavailableTests(ApiFixture api)
{
    private static async Task<string> Message(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == expected, $"Attendu {(int)expected}, reçu {(int)res.StatusCode} : {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("message").GetString()!;
    }

    [Fact]
    public async Task R6_sign_in_and_search_answer_503_when_the_directory_is_unreachable()
    {
        var login = await api.Client().PostAsJsonAsync("/api/auth/login", new { username = "demo.user", password = "secret" });
        Assert.StartsWith("Directory unreachable", await Message(login, HttpStatusCode.ServiceUnavailable));

        var search = await api.Client("User", "r6.user").GetAsync("/api/directory/search?q=demo");
        Assert.StartsWith("Directory unreachable", await Message(search, HttpStatusCode.ServiceUnavailable));

        // Incomplete entry: refused before any call to the directory.
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client().PostAsJsonAsync("/api/auth/login", new { username = "", password = "" })).StatusCode);
    }

    [Fact]
    public async Task R7_a_controller_that_does_not_answer_is_abandoned_after_the_timeout()
    {
        // Non-routable address: the TCP connection never succeeds; without a timeout, the system would wait much longer.
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ldap:Host"] = "10.255.255.1", ["Ldap:Port"] = "389", ["Ldap:BaseDn"] = "DC=test,DC=local",
            ["Ldap:BindUser"] = "CN=svc,DC=test,DC=local", ["Ldap:BindPassword"] = "x", ["Ldap:TimeoutSeconds"] = "1"
        }).Build();
        var ldap = new SAloha.Api.Core.Auth.LdapService(config, Microsoft.Extensions.Logging.Abstractions.NullLogger<SAloha.Api.Core.Auth.LdapService>.Instance);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        await Assert.ThrowsAsync<SAloha.Api.Core.Auth.DirectoryUnavailableException>(() => ldap.AuthenticateAsync("demo.user", "secret"));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"Abandon après {watch.Elapsed.TotalSeconds:0.0} s");
    }

    [Fact]
    public async Task RED_08_R6_the_accounts_of_the_sources_are_not_checked_without_a_directory()
    {
        // Controller not found: DirectoryUnavailableException, which the accounts route returns as 503 (the container does not send the article).
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ldap:Host"] = "dc01.mondomaine.local", ["Ldap:Port"] = "389", ["Ldap:BaseDn"] = "DC=mondomaine,DC=local",
            ["Ldap:BindUser"] = "CN=svc,DC=mondomaine,DC=local", ["Ldap:BindPassword"] = "x", ["Ldap:TimeoutSeconds"] = "1"
        }).Build();
        var ldap = new SAloha.Api.Core.Auth.LdapService(config, Microsoft.Extensions.Logging.Abstractions.NullLogger<SAloha.Api.Core.Auth.LdapService>.Instance);
        await Assert.ThrowsAsync<SAloha.Api.Core.Auth.DirectoryUnavailableException>(() => ldap.ExistingAsync(["lova.rabe"]));
    }
}
