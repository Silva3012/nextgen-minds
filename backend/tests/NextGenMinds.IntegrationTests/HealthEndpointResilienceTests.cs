using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace NextGenMinds.IntegrationTests;

public sealed class HealthEndpointResilienceTests
{
    private static readonly string[] _expectedProperties = ["database", "status", "version"];

    [Fact]
    public async Task GetHealth_DatabaseAcceptsConnectionButNeverAnswers_Returns503WithinProbeTimeout()
    {
        // A listener that accepts the TCP connection and never replies stands in for a black-holed host.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var factory = HealthTestFactory.Create($"Host=127.0.0.1;Port={port};Database=x;Username=x;Password=x;Timeout=30");
        using var client = factory.CreateClient();
        var stopwatch = Stopwatch.StartNew();

        var response = await client.GetAsync("/health", CancellationToken.None);

        stopwatch.Stop();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10), $"Took {stopwatch.Elapsed}");
    }

    [Fact]
    public async Task GetHealth_DatabaseUnreachable_BodyHasExactlyTheDocumentedShape()
    {
        using var factory = HealthTestFactory.Create("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", CancellationToken.None);

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(CancellationToken.None)).RootElement;
        var names = body.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(_expectedProperties, names);
        Assert.Matches(@"^\d+\.\d+\.\d+", body.GetProperty("version").GetString());
    }

    [Fact]
    public async Task GetHealth_DatabaseUnreachable_Returns503UnhealthyWithoutDetails()
    {
        // Port 1 is closed, so the connection is refused.
        using var factory = HealthTestFactory.Create("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=secret-pw;Timeout=2");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", CancellationToken.None);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync(CancellationToken.None);
        var body = JsonDocument.Parse(raw).RootElement;
        Assert.Equal("Unhealthy", body.GetProperty("status").GetString());
        Assert.Equal("Unhealthy", body.GetProperty("database").GetString());
        Assert.DoesNotContain("secret-pw", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("Npgsql", raw, StringComparison.Ordinal);
    }
}
