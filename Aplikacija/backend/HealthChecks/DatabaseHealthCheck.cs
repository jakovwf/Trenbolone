using Microsoft.Extensions.Diagnostics.HealthChecks;
using TrenboloneAPI.Context;

namespace TrenboloneAPI.HealthChecks;

public class DatabaseHealthCheck(ProjContext context) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext healthCheckContext,
        CancellationToken cancellationToken = default)
    {
        return await context.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Baza nije dostupna.");
    }
}
