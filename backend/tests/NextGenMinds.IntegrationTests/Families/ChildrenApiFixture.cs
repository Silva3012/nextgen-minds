using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Families;

/// <summary>One PostgreSQL container and API for all children tests; each test signs up its own family.</summary>
public sealed class ChildrenApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        Factory = AuthTestFactory.Create(_postgres.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    /// <summary>A client with its own cookie jar, signed in as a brand new family's parent.</summary>
    public async Task<HttpClient> CreateSignedInClientAsync()
    {
        var client = Factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/auth/signup",
            new
            {
                name = "Parent",
                email = $"parent-{Guid.NewGuid():N}@example.com",
                password = "correct horse battery",
                consent = true,
            },
            CancellationToken.None);
        response.EnsureSuccessStatusCode();
        return client;
    }
}
