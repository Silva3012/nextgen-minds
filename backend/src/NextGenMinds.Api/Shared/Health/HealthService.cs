using System.Reflection;

namespace NextGenMinds.Api.Shared.Health;

public sealed class HealthService(IDatabaseProbe databaseProbe) : IHealthService
{
    private static readonly string _version = ReadVersion();

    public async Task<HealthResponse> CheckAsync(CancellationToken cancellationToken)
    {
        var database = await databaseProbe.IsReachableAsync(cancellationToken)
            ? HealthState.Healthy
            : HealthState.Unhealthy;

        // The API is only healthy when everything it depends on is healthy.
        return new HealthResponse(database, _version, database);
    }

    private static string ReadVersion()
    {
        var informational = typeof(HealthService).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        // Drop the "+<commit>" build metadata the SDK appends.
        var version = informational?.Split('+')[0];
        return string.IsNullOrWhiteSpace(version) ? "0.0.0" : version;
    }
}
