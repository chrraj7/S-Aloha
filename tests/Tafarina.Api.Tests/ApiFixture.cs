using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tafarina.Api.Core.Search;
using Microsoft.IdentityModel.Tokens;
using Testcontainers.PostgreSql;

namespace Tafarina.Api.Tests;

/// <summary>
/// L'API réelle sur un PostgreSQL jetable : l'index unique et la concurrence
/// sont précisément ce que ces tests vérifient, une base en mémoire ne les
/// reproduirait pas. L'AD n'est pas sollicité : les jetons sont signés ici,
/// avec la clé de configuration, comme le ferait TokenService.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    internal const string JwtKey = "cle-de-test-uniquement-0123456789abcdef0123456789abcdef0123";

    // Image déjà présente localement : aucun téléchargement au lancement.
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("pgvector/pgvector:0.8.7-pg18").Build();

    private WebApplicationFactory<Program> _factory = null!;

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", _db.GetConnectionString())
            .UseSetting("Jwt:Key", JwtKey)
            .UseSetting("Jwt:Issuer", "Tafarina")
            // Découverte : pas de lancement planifié (seuls les lancements des tests), coffre configuré.
            .UseSetting("Discovery:IntervalMinutes", "0")
            .UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
            // Embeddings déterministes à la place du service Ollama (ADR-0013).
            .ConfigureTestServices(s =>
            {
                s.RemoveAll<IEmbeddingClient>();
                s.AddSingleton<IEmbeddingClient, FakeEmbeddingClient>();
                // Rôle d'un autre compte (INC-13) : annuaire de test, sans LDAP.
                s.RemoveAll<Tafarina.Api.Core.Auth.IUserDirectory>();
                s.AddSingleton<Tafarina.Api.Core.Auth.IUserDirectory, FakeUserDirectory>();
                // Connexion (S5) : mot de passe de test, sinon le vrai service LDAP (injoignable).
                s.AddSingleton<FakeUserDirectory>();
                s.RemoveAll<Tafarina.Api.Core.Auth.IAuthenticator>();
                s.AddSingleton<Tafarina.Api.Core.Auth.IAuthenticator, FakeAuthenticator>();
                s.RemoveAll<Tafarina.Api.Core.Auth.IDirectoryRoster>();
                s.AddSingleton<Tafarina.Api.Core.Auth.IDirectoryRoster, FakeRoster>();
                // Collecteurs de découverte factices : ni réseau ni annuaire pendant les tests.
                s.RemoveAll<Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery.IDiscoveryCollector>();
                foreach (var type in Tafarina.Api.Modules.ServiceConfigurationManagement.DiscoveryJob.ScanTypes)
                    s.AddScoped<Tafarina.Api.Modules.ServiceConfigurationManagement.Discovery.IDiscoveryCollector>(_ => new FakeCollector(type));
            }));
    }

    /// <summary>Accès direct à la base, pour simuler ce que l'API ne fait pas (nouvelle version embarquée…).</summary>
    public Tafarina.Api.Core.Data.AppDbContext Database() =>
        new(new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<Tafarina.Api.Core.Data.AppDbContext>()
            .UseNpgsql(_db.GetConnectionString()).Options);

    public HttpClient Client(string role = "Admin", string username = "hery.rakoto", params string[] groups)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(username, role, groups));
        return client;
    }

    /// <summary>Client sans jeton, qui garde ses cookies (session du navigateur, S5).</summary>
    public HttpClient AnonymousClient() => _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    internal static string Token(string username, string role, params string[] groups)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var token = new JwtSecurityToken(
            issuer: "Tafarina",
            audience: "Tafarina",   // S8
            claims: [new Claim(ClaimTypes.Name, username), new Claim("displayName", username), new Claim(ClaimTypes.Role, role),
                     .. groups.Select(g => new Claim(Tafarina.Api.Core.Auth.Principals.GroupClaim, g))],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _db.DisposeAsync();
    }
}

// Collections des tests d'API, par domaine. Chacune a sa base et son API (sa propre ApiFixture) :
// xUnit mène les collections en même temps, les classes d'une même collection l'une après l'autre.
// Une nouvelle classe va dans la collection de son domaine, « api » par défaut. Deux classes qui
// touchent un même état statique de l'API restent dans la même collection (enrôlement des agents :
// AgentEnrollGuard, dans « api-cmdb ») ; une classe qui change un état statique des tests, que
// toutes les API lisent, passe à part (« api-seul »). Un cache d'aide aux tests se garde par fixture
// (ChangeTestData).

/// <summary>Socle, administration, droits, recherche, notifications : la collection par défaut.</summary>
[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture>;

/// <summary>CMDB, découverte, agent d'inventaire, cartographie et résilience.</summary>
[CollectionDefinition("api-cmdb")]
public class ApiCmdbCollection : ICollectionFixture<ApiFixture>;

/// <summary>Fonctionnalités optionnelles : tri, CMDB et rédaction assistés, modèle de langage, propositions.</summary>
[CollectionDefinition("api-fonctionnalites")]
public class ApiFonctionnalitesCollection : ICollectionFixture<ApiFixture>;

/// <summary>Pratiques : incidents, problèmes, changements, demandes, connaissance, niveaux de service, conformité.</summary>
[CollectionDefinition("api-pratiques")]
public class ApiPratiquesCollection : ICollectionFixture<ApiFixture>;

/// <summary>
/// Seule, après les autres : <see cref="FakeRoster.Unavailable"/> et <see cref="FakeEmbeddingClient.Available"/>
/// sont statiques, et l'annuaire ou le service d'embeddings coupés le seraient pour toutes les API en même temps.
/// </summary>
[CollectionDefinition("api-seul", DisableParallelization = true)]
public class ApiSeulCollection : ICollectionFixture<ApiFixture>;
