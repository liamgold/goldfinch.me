using System;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Goldfinch.Web.Infrastructure;

/// <summary>
/// Answers Azure App Service's infrastructure probes before the Kentico pipeline runs.
/// <para>
/// App Service sends these requests to the instance's internal address rather than a website
/// channel domain, so Xperience can't resolve a channel for them. Left to the normal pipeline, the
/// CSP middleware and the error page both throw "Channel name must not be empty" / "Website data
/// context could not be retrieved", logging a burst of errors on every deploy and failing health checks.
/// </para>
/// </summary>
public static class AppServiceProbesConfiguration
{
    /// <summary>Path for the App Service health check (Monitoring → Health check).</summary>
    public const string HEALTH_CHECK_PATH = "/health";

    /// <summary>
    /// Fixed dummy path App Service on Linux requests at container start-up to check the app can
    /// serve requests. Any HTTP response counts as up, so it only needs a cheap 404.
    /// </summary>
    public const string CONTAINER_WARMUP_PATH = "/robots933456.txt";

    public static IServiceCollection AddAppServiceProbes(this IServiceCollection services)
    {
        // Liveness only: reports healthy once the app can serve requests. No database check, so a
        // transient database blip doesn't get a healthy instance restarted.
        services.AddHealthChecks();

        return services;
    }

    /// <summary>
    /// Short-circuits the probe paths. Call early in the pipeline — before routing, Kentico and
    /// the CSP middleware — so the probes never need a website channel.
    /// </summary>
    public static WebApplication UseAppServiceProbes(this WebApplication app)
    {
        app.UseHealthChecks(HEALTH_CHECK_PATH);

        app.Use(async (context, next) =>
        {
            if (context.Request.Path.Equals(CONTAINER_WARMUP_PATH, StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next(context);
        });

        return app;
    }
}
