using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using SAloha.Api.Core.Data;
using Testcontainers.PostgreSql;

namespace SAloha.Api.Tests;

/// <summary>
/// O1: preparing the database at start-up or through a deployment step ("--migrate"),
/// <c>Database:MigrateOnStartup</c>, SLA deadlines caught up in the background. Database
/// specific to these tests: they start from an empty database.
/// </summary>
public class StartupTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _server = new PostgreSqlBuilder("pgvector/pgvector:0.8.7-pg18").Build();

    public Task InitializeAsync() => _server.StartAsync();
    public Task DisposeAsync() => _server.DisposeAsync().AsTask();

    /// <summary>Empty database, specific to the test, on the class's shared server.</summary>
    private async Task<string> EmptyDatabase(string name)
    {
        await using (var conn = new NpgsqlConnection(_server.GetConnectionString()))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", conn);
            await cmd.ExecuteNonQueryAsync();
        }
        return new NpgsqlConnectionStringBuilder(_server.GetConnectionString()) { Database = name }.ConnectionString;
    }

    private static AppDbContext Db(string cs) => new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(cs).Options);

    private static IConfiguration Config(bool migrateOnStartup) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Database:MigrateOnStartup"] = migrateOnStartup.ToString() }).Build();

    [Fact]
    public async Task O1_without_migration_at_start_up_a_lagging_database_is_refused()
    {
        await using var db = Db(await EmptyDatabase("retard"));
        var error = Assert.Throws<InvalidOperationException>(() => DatabaseSchema.Prepare(db, Config(false), NullLogger.Instance, migrateOnly: false));
        Assert.Contains("--migrate", error.Message);
        Assert.NotEmpty(await db.Database.GetPendingMigrationsAsync());   // nothing has been applied
    }

    [Fact]
    public async Task O1_the_migrate_step_prepares_the_database_even_without_migration_at_start_up()
    {
        var cs = await EmptyDatabase("etape");
        await using (var db = Db(cs))
            DatabaseSchema.Prepare(db, Config(false), NullLogger.Instance, migrateOnly: true);
        await using var check = Db(cs);
        Assert.Empty(await check.Database.GetPendingMigrationsAsync());
        Assert.True(await check.SecurityObjectives.AnyAsync());   // NIS 2 referential aligned (ADR-0012)
        // Up-to-date database: the API starts without migrating itself.
        DatabaseSchema.Prepare(check, Config(false), NullLogger.Instance, migrateOnly: false);
    }

    [Fact]
    public async Task O1_SLA_deadlines_caught_up_in_the_background_and_visible_in_health()
    {
        var cs = await EmptyDatabase("rattrapage");
        await using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Default", cs)
            .UseSetting("Jwt:Key", ApiFixture.JwtKey)
            .UseSetting("Jwt:Issuer", "S-Aloha")
            .UseSetting("Discovery:IntervalMinutes", "0"));
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFixture.Token("admin.o1", "Admin"));
        JsonElement component = default;
        for (var i = 0; i < 50; i++)
        {
            var health = JsonDocument.Parse(await (await client.GetAsync("/api/admin/health")).Content.ReadAsStringAsync()).RootElement;
            component = health.GetProperty("components").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "SLA due date backfill");
            if (component.GetProperty("message").GetString()!.StartsWith("Done on")) break;
            await Task.Delay(100);
        }
        Assert.Equal("OK", component.GetProperty("state").GetString());
        Assert.StartsWith("Done on", component.GetProperty("message").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/incidents")).StatusCode);
    }
}
