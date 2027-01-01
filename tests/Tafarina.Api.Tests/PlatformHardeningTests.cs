using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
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
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var body = new { username = "rl.user", password = FakeAuthenticator.Password };
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", body)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", body)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("/api/auth/login", body)).StatusCode);
    }

    [Fact]
    public async Task X_Forwarded_Proto_est_ignore_hors_proxies_declares()
    {
        await using var factory = ProductionFactory();
        var ctx = await factory.Server.SendAsync(c =>
        {
            c.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");
            c.Request.Method = HttpMethods.Post;
            c.Request.Path = "/api/auth/login";
            c.Request.Scheme = "http";
            c.Request.Host = new HostString("localhost");
            c.Request.ContentType = "application/json";
            c.Request.Headers["X-Forwarded-Proto"] = "https";
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new { username = "fp.user", password = FakeAuthenticator.Password });
            c.Request.Body = new MemoryStream(bytes);
            c.Request.ContentLength = bytes.Length;
        });
        Assert.Equal(StatusCodes.Status200OK, ctx.Response.StatusCode);
        var cookie = Assert.Single(ctx.Response.Headers.SetCookie, c => c is not null && c.StartsWith("tafarina_session="))!;
        Assert.DoesNotContain("secure", cookie.ToLowerInvariant());
    }

    [Fact]
    public async Task La_limitation_de_debit_distingue_deux_clients_derriere_un_proxy_declare()
    {
        await using var factory = ProductionFactory(
            ("RateLimit:LoginPerMinute", "2"),
            ("ForwardedHeaders:KnownProxies:0", "10.99.0.2"));
        async Task<int> LoginViaProxy(string user, string clientIp)
        {
            var ctx = await factory.Server.SendAsync(c =>
            {
                c.Connection.RemoteIpAddress = IPAddress.Parse("10.99.0.2");
                c.Request.Method = HttpMethods.Post;
                c.Request.Path = "/api/auth/login";
                c.Request.Scheme = "http";
                c.Request.Host = new HostString("localhost");
                c.Request.ContentType = "application/json";
                c.Request.Headers["X-Forwarded-For"] = clientIp;
                var bytes = JsonSerializer.SerializeToUtf8Bytes(new { username = user, password = FakeAuthenticator.Password });
                c.Request.Body = new MemoryStream(bytes);
                c.Request.ContentLength = bytes.Length;
            });
            return ctx.Response.StatusCode;
        }
        Assert.Equal(StatusCodes.Status200OK, await LoginViaProxy("rl.a", "198.51.100.10"));
        Assert.Equal(StatusCodes.Status200OK, await LoginViaProxy("rl.a", "198.51.100.10"));
        Assert.Equal(StatusCodes.Status429TooManyRequests, await LoginViaProxy("rl.a", "198.51.100.10"));
        Assert.Equal(StatusCodes.Status200OK, await LoginViaProxy("rl.b", "198.51.100.20"));
    }

    [Fact]
    public void ParseSoap_refuse_les_DTD_et_lit_un_message_valide()
    {
        var valid = WsManClient.ParseSoap("<Envelope><Body><ok>1</ok></Body></Envelope>");
        Assert.Equal("1", valid.Descendants("ok").Single().Value);
        Assert.Throws<XmlException>(() => WsManClient.ParseSoap("<!DOCTYPE x [<!ENTITY a 'b'>]><x>&a;</x>"));
    }
}
