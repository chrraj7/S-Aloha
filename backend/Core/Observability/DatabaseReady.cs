using Microsoft.Extensions.Diagnostics.HealthChecks;
using SAloha.Api.Core.Data;

namespace SAloha.Api.Core.Observability;

/// <summary>
/// O1: readiness (`/health/ready`) = the database answers. Without an EF check package: a connection is enough, and
/// the failure returns no detail (neither host nor driver message).
/// </summary>
public sealed class DatabaseReady(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : new HealthCheckResult(context.Registration.FailureStatus);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return new HealthCheckResult(context.Registration.FailureStatus);
        }
    }
}
