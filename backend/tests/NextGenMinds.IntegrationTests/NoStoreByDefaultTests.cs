using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests;

/// <summary>API answers hold family and child data, so none may be kept by a browser or proxy unless an endpoint opts in.</summary>
public sealed class NoStoreByDefaultTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Theory]
    [InlineData("/health")]
    [InlineData("/auth/me")]
    [InlineData("/no-such-route")]
    public async Task Get_AnyResponse_SaysNoStore(string path)
    {
        using var factory = HealthTestFactory.Create(_postgres.GetConnectionString());
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path, CancellationToken.None);

        Assert.True(response.Headers.CacheControl?.NoStore, $"{path} answered {(int)response.StatusCode} without no-store");
    }
}
