using System.Net;
using System.Net.Http.Json;
using System.Xml;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Search;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Tests;

/// <summary>
/// Réglages par défaut de l'API : Swagger absent hors développement, X-Forwarded-Proto réservé aux
/// proxies déclarés, limitation de débit (429) sur la connexion, lecture XML WS-Management sans DTD.
/// </summary>
[Collection("api")]
public class PlatformHardeningTests(ApiFixture api)
{
    private const string ProdJwtKey = "cle-de-test-production-0123456789abcdef0123456789abcdef0123456789";

    private WebApplicationFactory<Program> ProductionFactory(params (string Key, string Value)[] extra)
    {
        using var db = api.Database();
        var conn = db.Database.GetConnectionString()!;
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("ConnectionStrings:Default", conn);
            b.UseSetting("Jwt:Key", ProdJwtKey);
            b.UseSetting("Jwt:Issuer", "Tafarina");
            b.UseSetting("Ldap:BindPassword", "mot-de-passe-annuaire-test");
            b.UseSetting("Discovery:IntervalMinutes", "0");
            b.UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789");
            foreach (var (key, value) in extra) b.UseSetting(key, value);
            b.ConfigureServices(s =>
            {
                s.RemoveAll<IEmbeddingClient>();
                s.AddSingleton<IEmbeddingClient, FakeEmbeddingClient>();
                s.RemoveAll<IUserDirectory>();
                s.AddSingleton<IUserDirectory, FakeUserDirectory>();
                s.AddSingleton<FakeUserDirectory>();
                s.RemoveAll<IAuthenticator>();
                s.AddSingleton<IAuthenticator, FakeAuthenticator>();
            });
        });
    }

    [Fact]
    public async Task Swagger_est_desactive_par_defaut_en_production()
    {
        await using var factory = ProductionFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }

    [Fact]
    public async Task La_connexion_est_limitee_en_debit_avec_un_429()
    {
        await using var factory = ProductionFactory(("RateLimit:LoginPerMinute", "2"));
        using var client = factory.CreateClient();
        var body = new { username = "rl.user", password = FakeAuthenticator.Password };
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", body)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", body)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("/api/auth/login", body)).StatusCode);
    }

    [Fact]
    public async Task X_Forwarded_Proto_est_ignore_hors_proxies_declares()
    {
        await using var factory = ProductionFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { username = "fp.user", password = FakeAuthenticator.Password })
        };
        req.Headers.Add("X-Forwarded-Proto", "https");
        var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var cookie = Assert.Single(res.Headers.GetValues("Set-Cookie"), c => c.StartsWith("tafarina_session="));
        Assert.DoesNotContain("secure", cookie.ToLowerInvariant());
    }

    [Fact]
    public void ParseSoap_refuse_les_DTD_et_lit_un_message_valide()
    {
        var valid = WsManClient.ParseSoap("<Envelope><Body><ok>1</ok></Body></Envelope>");
        Assert.Equal("1", valid.Descendants("ok").Single().Value);
        Assert.Throws<XmlException>(() => WsManClient.ParseSoap("<!DOCTYPE x [<!ENTITY a 'b'>]><x>&a;</x>"));
    }
}
