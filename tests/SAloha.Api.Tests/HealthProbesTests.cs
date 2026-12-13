using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SAloha.Api.Core.Data;
using SAloha.Api.Core.Observability;

namespace SAloha.Api.Tests;

/// <summary>O1 (part 1, #121): liveness and readiness probes, without a token.</summary>
[Collection("api")]
public class HealthProbesTests(ApiFixture api)
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task O1_the_probes_answer_200_without_a_token_and_without_detail(string route)
    {
        var res = await api.AnonymousClient().GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        // Neither connection string nor version: the state alone.
        Assert.Equal("Healthy", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task O1_database_unreachable_availability_failing()
    {
        // Port 1: no database answers there; the connection fails without waiting.
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2").Options);
        var result = await new DatabaseReady(db).CheckHealthAsync(new HealthCheckContext
        {
            Registration = new HealthCheckRegistration("database", _ => null!, HealthStatus.Unhealthy, null)
        });
        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }
}
