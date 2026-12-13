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
using SAloha.Api.Core.Search;
using Microsoft.IdentityModel.Tokens;
using Testcontainers.PostgreSql;

namespace SAloha.Api.Tests;

/// <summary>
/// The real API on a throwaway PostgreSQL: the unique index and concurrency
/// are precisely what these tests check, an in-memory database would not
/// reproduce them. The AD is not called: the tokens are signed here,
/// with the configuration key, as TokenService would do.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    internal const string JwtKey = "cle-de-test-uniquement-0123456789abcdef0123456789abcdef0123";

    // Image already present locally: no download at start-up.
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("pgvector/pgvector:0.8.7-pg18").Build();

    private WebApplicationFactory<Program> _factory = null!;

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", _db.GetConnectionString())
            .UseSetting("Jwt:Key", JwtKey)
            .UseSetting("Jwt:Issuer", "S-Aloha")
            // Discovery: no scheduled run (only the tests' runs), vault configured.
            .UseSetting("Discovery:IntervalMinutes", "0")
            .UseSetting("Discovery:VaultKey", "cle-du-coffre-de-test-uniquement-0123456789")
            // Deterministic embeddings instead of the Ollama service (ADR-0013).
            .ConfigureTestServices(s =>
            {
                s.RemoveAll<IEmbeddingClient>();
                s.AddSingleton<IEmbeddingClient, FakeEmbeddingClient>();
                // Role of another account (INC-13): test directory, without LDAP.
                s.RemoveAll<SAloha.Api.Core.Auth.IUserDirectory>();
                s.AddSingleton<SAloha.Api.Core.Auth.IUserDirectory, FakeUserDirectory>();
                // Sign-in (S5): test password, otherwise the real LDAP service (unreachable).
                s.AddSingleton<FakeUserDirectory>();
                s.RemoveAll<SAloha.Api.Core.Auth.IAuthenticator>();
                s.AddSingleton<SAloha.Api.Core.Auth.IAuthenticator, FakeAuthenticator>();
                s.RemoveAll<SAloha.Api.Core.Auth.IDirectoryRoster>();
                s.AddSingleton<SAloha.Api.Core.Auth.IDirectoryRoster, FakeRoster>();
                // Fake discovery collectors: neither network nor directory during the tests.
                s.RemoveAll<SAloha.Api.Modules.ServiceConfigurationManagement.Discovery.IDiscoveryCollector>();
                foreach (var type in SAloha.Api.Modules.ServiceConfigurationManagement.DiscoveryJob.ScanTypes)
                    s.AddScoped<SAloha.Api.Modules.ServiceConfigurationManagement.Discovery.IDiscoveryCollector>(_ => new FakeCollector(type));
            }));
    }

    /// <summary>Direct access to the database, to simulate what the API does not do (new built-in version…).</summary>
    public SAloha.Api.Core.Data.AppDbContext Database() =>
        new(new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<SAloha.Api.Core.Data.AppDbContext>()
            .UseNpgsql(_db.GetConnectionString()).Options);

    public HttpClient Client(string role = "Admin", string username = "hery.rakoto", params string[] groups)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(username, role, groups));
        return client;
    }

    /// <summary>Client without a token, which keeps its cookies (browser session, S5).</summary>
    public HttpClient AnonymousClient() => _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    internal static string Token(string username, string role, params string[] groups)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var token = new JwtSecurityToken(
            issuer: "S-Aloha",
            audience: "S-Aloha",   // S8
            claims: [new Claim(ClaimTypes.Name, username), new Claim("displayName", username), new Claim(ClaimTypes.Role, role),
                     .. groups.Select(g => new Claim(SAloha.Api.Core.Auth.Principals.GroupClaim, g))],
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

// API test collections, by domain. Each has its database and its API (its own ApiFixture):
// xUnit runs the collections at the same time, the classes of a collection one after the other.
// A new class goes into the collection of its domain, "api" by default. Two classes that
// touch the same static state of the API stay in the same collection (agent enrolment:
// AgentEnrollGuard, in "api-cmdb"); a class that changes a static state of the tests, which
// all the APIs read, goes apart ("api-seul"). A test helper cache is kept per fixture
// (ChangeTestData).

/// <summary>Base, administration, rights, search, notifications: the default collection.</summary>
[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture>;

/// <summary>CMDB, discovery, inventory agent, map and resilience.</summary>
[CollectionDefinition("api-cmdb")]
public class ApiCmdbCollection : ICollectionFixture<ApiFixture>;

/// <summary>Optional features: assisted triage, CMDB and drafting, language model, proposals.</summary>
[CollectionDefinition("api-fonctionnalites")]
public class ApiFonctionnalitesCollection : ICollectionFixture<ApiFixture>;

/// <summary>Practices: incidents, problems, changes, requests, knowledge, service levels, compliance.</summary>
[CollectionDefinition("api-pratiques")]
public class ApiPratiquesCollection : ICollectionFixture<ApiFixture>;

/// <summary>
/// Alone, after the others: <see cref="FakeRoster.Unavailable"/> and <see cref="FakeEmbeddingClient.Available"/>
/// are static, and the directory or the embedding service switched off would be so for all the APIs at the same time.
/// </summary>
[CollectionDefinition("api-seul", DisableParallelization = true)]
public class ApiSeulCollection : ICollectionFixture<ApiFixture>;
