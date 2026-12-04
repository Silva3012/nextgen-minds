using NextGenMinds.Api.Shared.Health;

namespace NextGenMinds.UnitTests;

public sealed class HealthServiceTests
{
    [Fact]
    public async Task CheckAsync_DatabaseReachable_ReturnsHealthy()
    {
        var service = new HealthService(new FakeProbe(true));

        var result = await service.CheckAsync(CancellationToken.None);

        Assert.Equal(HealthState.Healthy, result.Status);
        Assert.Equal(HealthState.Healthy, result.Database);
    }

    [Fact]
    public async Task CheckAsync_DatabaseUnreachable_ReturnsUnhealthy()
    {
        var service = new HealthService(new FakeProbe(false));

        var result = await service.CheckAsync(CancellationToken.None);

        Assert.Equal(HealthState.Unhealthy, result.Status);
        Assert.Equal(HealthState.Unhealthy, result.Database);
    }

    [Fact]
    public async Task CheckAsync_Always_ReturnsVersionWithoutBuildMetadata()
    {
        var service = new HealthService(new FakeProbe(true));

        var result = await service.CheckAsync(CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(result.Version));
        Assert.DoesNotContain('+', result.Version);
    }

    private sealed class FakeProbe(bool reachable) : IDatabaseProbe
    {
        public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Task.FromResult(reachable);
    }
}
