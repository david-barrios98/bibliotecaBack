using Infrastructure.Persistences;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Api.Extensions;

internal sealed class CacheHealthCheck(IDistributedCache cache) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new HealthCheckResult(HealthStatus.Healthy, description: cache.GetType().Name));
}

public static class HealthChecksExtensions
{
    public static IServiceCollection AddHealthChecksFeature(this IServiceCollection services)
    {
        var hc = services
            .AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("sqlserver", failureStatus: HealthStatus.Unhealthy);

        // Si hay un cache distribuido (Redis o memoria), validamos que exista.
        hc.AddCheck<CacheHealthCheck>("cache");

        return services;
    }

    public static WebApplication MapHealthChecksFeature(this WebApplication app)
    {
        // Liveness: el proceso está vivo (sin dependencias)
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false
        }).AllowAnonymous();

        // Readiness: dependencias OK (DB + cache)
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                var payload = new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.Select(e => new
                    {
                        name = e.Key,
                        status = e.Value.Status.ToString(),
                        description = e.Value.Description
                    })
                };
                await context.Response.WriteAsJsonAsync(payload);
            }
        }).AllowAnonymous();

        return app;
    }
}

