using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;
using Trivium.AspNetCore.Health;

namespace Trivium.AspNetCore;

/// <summary>Maps the Trivium health endpoint into an ASP.NET Core application.</summary>
public static class TriviumHealthEndpointExtensions
{
    // ReSharper disable once UnusedMethodReturnValue.Global
    /// <summary>
    /// Maps a health endpoint that writes the report as JSON. The payload includes the report status, the total
    /// duration, and each check's status, description, duration and data. Exceptions are never included.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern. The default is <c>/health</c>.</param>
    /// <returns>The endpoint convention builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoints"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="pattern"/> is empty.</exception>
    public static IEndpointConventionBuilder MapTriviumHealth(
        this IEndpointRouteBuilder endpoints,
        string pattern = "/health")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        return endpoints.MapHealthChecks(pattern, new HealthCheckOptions
        {
            ResponseWriter = TriviumHealthResponseWriter.WriteAsync
        });
    }
}
