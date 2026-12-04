using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests;

public sealed class HealthEndpointTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task GetHealth_DatabaseUp_Returns200Healthy()
    {
        using var factory = CreateFactory(_postgres.GetConnectionString());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.Equal("Healthy", body.GetProperty("status").GetString());
        Assert.Equal("Healthy", body.GetProperty("database").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("version").GetString()));
    }

    [Fact]
    public async Task GetHealth_DatabaseUnreachable_Returns503UnhealthyWithoutDetails()
    {
        // Port 1 is closed, so the connection is refused.
        using var factory = CreateFactory("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=secret-pw;Timeout=2");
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

    [Fact]
    public async Task GetOpenApiDocument_Always_DescribesHealthEndpoint()
    {
        using var factory = CreateFactory(_postgres.GetConnectionString());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync(CancellationToken.None);
        Assert.Contains("\"/health\"", raw, StringComparison.Ordinal);
        Assert.Contains("HealthResponse", raw, StringComparison.Ordinal);
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:Postgres", connectionString));
}
