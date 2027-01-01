using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tafarina.Api.Core.Auth;
using Tafarina.Api.Core.Search;
using Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery;

namespace Tafarina.Api.Tests;

/// <summary>
/// Réglages par défaut de l'API : Swagger absent hors développement, X-Forwarded-Proto réservé aux
/// proxies déclarés, échecs de connexion comptés par identifiant (429), lecture XML WS-Management sans DTD.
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
                s.AddSingleton<IAuthenticator, StubAuthenticator>();
            });
        });
    }

    /// <summary>Annuaire sans LDAP : bon mot de passe, mauvais mot de passe (null) ou annuaire coupé.</summary>
    private sealed class StubAuthenticator : IAuthenticator
    {
        public const string Outage = "annuaire-coupe";

        public async Task<(string Username, string DisplayName, string Role, IReadOnlyCollection<string> Groups)?> AuthenticateAsync(string username, string password)
        {
            // L'annuaire répond en différé : des essais simultanés se chevauchent.
            await Task.Delay(20);
            if (password == Outage) throw new DirectoryUnavailableException("Annuaire injoignable (test)");
            if (password != FakeAuthenticator.Password) return null;
            return (username, username, username.StartsWith("admin") ? "Admin" : "User", []);
        }
    }

    /// <summary>Une minute entière devant soi : les compteurs repartent à chaque minute de l'horloge.</summary>
    private static async Task FullMinuteAsync()
    {
        var left = 60 - DateTime.UtcNow.Second;
        if (left < 20) await Task.Delay(TimeSpan.FromSeconds(left + 1));
    }

    private static async Task<HttpStatusCode> LoginAsync(HttpClient client, string username, string password = "mauvais")
    {
        using var res = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        return res.StatusCode;
    }

    private static HttpClient Browser(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    /// <summary>Requête relayée par un proxy qui annonce HTTPS, depuis l'adresse donnée.</summary>
    private static Task<HttpContext> ForwardedAsync(WebApplicationFactory<Program> factory, string from, string method, string path,
        object? body = null, string? bearer = null, string? forwardedFor = null) => factory.Server.SendAsync(c =>
    {
        c.Connection.RemoteIpAddress = IPAddress.Parse(from);
        c.Request.Method = method;
        c.Request.Path = path;
        c.Request.Scheme = "http";
        c.Request.Host = new HostString("localhost");
        c.Request.Headers["X-Forwarded-Proto"] = "https";
        if (forwardedFor is not null) c.Request.Headers["X-Forwarded-For"] = forwardedFor;
        if (bearer is not null) c.Request.Headers.Authorization = $"Bearer {bearer}";
        if (body is null) return;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(body);
        c.Request.ContentType = "application/json";
        c.Request.Body = new MemoryStream(bytes);
        c.Request.ContentLength = bytes.Length;
    });

    private static string SessionCookieOf(HttpContext ctx)
    {
        Assert.Equal(StatusCodes.Status200OK, ctx.Response.StatusCode);
        return Assert.Single(ctx.Response.Headers.SetCookie, c => c is not null && c.StartsWith("tafarina_session="))!.ToLowerInvariant();
    }

    [Fact]
    public async Task Swagger_est_desactive_par_defaut_en_production()
    {
        await using var factory = ProductionFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }

    [Fact]
    public async Task Les_connexions_reussies_ne_sont_jamais_limitees()
    {
        // Derrière le proxy, tous les utilisateurs arrivent de la même adresse : une équipe entière se connecte.
        await using var factory = ProductionFactory(("RateLimit:LoginPerMinute", "2"));
        using var client = Browser(factory);
        for (var i = 0; i < 15; i++) Assert.Equal(HttpStatusCode.OK, await LoginAsync(client, $"equipe{i}", FakeAuthenticator.Password));
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.OK, await LoginAsync(client, "meme.compte", FakeAuthenticator.Password));
    }

    [Fact]
    public async Task Les_echecs_d_un_identifiant_le_limitent_sans_toucher_les_autres()
    {
        await using var factory = ProductionFactory(("RateLimit:LoginPerMinute", "3"));
        using var client = Browser(factory);
        await FullMinuteAsync();
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(client, "cible"));

        using var refused = await client.PostAsJsonAsync("/api/auth/login", new { username = "cible", password = FakeAuthenticator.Password });
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        Assert.Contains("Trop d'essais", JsonDocument.Parse(await refused.Content.ReadAsStringAsync()).RootElement.GetProperty("message").GetString());

        // Casse, espaces et accents ne donnent pas un compteur neuf : l'annuaire y lit le même compte.
        foreach (var same in new[] { "CIBLE", "  cible ", "cîble" })
            Assert.Equal(HttpStatusCode.TooManyRequests, await LoginAsync(client, same));
        // Même adresse, autre identifiant.
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(client, "voisin", FakeAuthenticator.Password));
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(client, "voisin"));
    }

    [Fact]
    public async Task Des_essais_simultanes_ne_depassent_pas_la_limite()
    {
        await using var factory = ProductionFactory(("RateLimit:LoginPerMinute", "3"));
        using var client = Browser(factory);
        await FullMinuteAsync();
        var codes = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => LoginAsync(client, "rafale")));
        Assert.Equal(3, codes.Count(c => c == HttpStatusCode.Unauthorized));
        Assert.Equal(17, codes.Count(c => c == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task Un_annuaire_injoignable_ne_compte_pas_comme_un_echec()
    {
        await using var factory = ProductionFactory(("RateLimit:LoginPerMinute", "2"));
        using var client = Browser(factory);
        await FullMinuteAsync();
        for (var i = 0; i < 4; i++) Assert.Equal(HttpStatusCode.ServiceUnavailable, await LoginAsync(client, "patient", StubAuthenticator.Outage));
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(client, "patient", FakeAuthenticator.Password));
    }

    [Theory]
    [InlineData("203.0.113.10", false)]     // proxy non déclaré
    [InlineData("10.89.0.7", true)]         // réseau déclaré
    [InlineData("::ffff:10.89.0.7", true)]  // le même, vu par une écoute IPv6
    [InlineData("192.0.2.5", true)]         // adresse déclarée
    public async Task X_Forwarded_Proto_n_est_cru_que_des_proxies_declares(string from, bool trusted)
    {
        await using var factory = ProductionFactory(("ForwardedHeaders:KnownNetworks:0", "10.89.0.0/24"), ("ForwardedHeaders:KnownProxies:0", "192.0.2.5"));
        var login = await ForwardedAsync(factory, from, HttpMethods.Post, "/api/auth/login", new { username = "fp.user", password = FakeAuthenticator.Password });
        Assert.Equal(trusted, SessionCookieOf(login).Contains("; secure"));
    }

    [Theory]
    [InlineData("203.0.113.10", "Dégradé")]
    [InlineData("10.89.0.7", "OK")]
    public async Task ADM_20_la_sante_signale_un_proxy_HTTPS_non_declare(string from, string expected)
    {
        await using var factory = ProductionFactory(("ForwardedHeaders:KnownNetworks:0", "10.89.0.0/24"));
        using var client = Browser(factory);
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "admin.proxy", password = FakeAuthenticator.Password, returnToken = true });
        var token = JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString();

        var health = await ForwardedAsync(factory, from, HttpMethods.Get, "/api/admin/health", bearer: token);
        Assert.Equal(StatusCodes.Status200OK, health.Response.StatusCode);
        var root = (await JsonDocument.ParseAsync(health.Response.Body)).RootElement;
        var line = Assert.Single(root.GetProperty("components").EnumerateArray(), c => c.GetProperty("name").GetString() == "HTTPS et proxy");
        Assert.Equal(expected, line.GetProperty("state").GetString());
        if (expected == "Dégradé") Assert.Contains(from, line.GetProperty("message").GetString());
    }

    [Fact]
    public async Task CFG_59_les_refus_d_enrolement_se_comptent_par_poste_derriere_un_proxy_declare()
    {
        await using var factory = ProductionFactory(("ForwardedHeaders:KnownNetworks:0", "10.89.0.0/24"));
        await FullMinuteAsync();
        async Task<int> Enroll(string forwardedFor) => (await ForwardedAsync(factory, "10.89.0.7", HttpMethods.Post, "/api/agent/enroll",
            new { token = "jeton-inconnu", hostname = "poste-test" }, forwardedFor: forwardedFor)).Response.StatusCode;

        for (var i = 0; i < 10; i++) Assert.Equal(StatusCodes.Status401Unauthorized, await Enroll("198.51.100.10"));
        // L'adresse que le client écrit lui-même, avant celle qu'ajoute nginx, ne change rien.
        Assert.Equal(StatusCodes.Status429TooManyRequests, await Enroll("192.0.2.77, 198.51.100.10"));
        Assert.Equal(StatusCodes.Status401Unauthorized, await Enroll("198.51.100.20"));
    }

    [Fact]
    public void Un_proxy_declare_illisible_est_signale()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:KnownProxies:0"] = "192.0.2.5", ["ForwardedHeaders:KnownProxies:1"] = "proxy.exemple.org",
            ["ForwardedHeaders:KnownNetworks:0"] = "10.1.0.0/16", ["ForwardedHeaders:KnownNetworks:1"] = "10.1.0.0", ["ForwardedHeaders:KnownNetworks:2"] = "",
        }).Build();
        Assert.Equal(["proxy.exemple.org", "10.1.0.0"], TrustedProxies.Unreadable(config));
    }

    [Fact]
    public void ParseSoap_refuse_les_DTD_et_lit_un_message_valide()
    {
        var valid = WsManClient.ParseSoap("<Envelope><Body><ok>1</ok></Body></Envelope>");
        Assert.Equal("1", valid.Descendants("ok").Single().Value);
        Assert.Throws<XmlException>(() => WsManClient.ParseSoap("<!DOCTYPE x [<!ENTITY a 'b'>]><x>&a;</x>"));
    }
}
