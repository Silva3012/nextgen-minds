namespace NextGenMinds.Api.Shared.Health;

public interface IHealthService
{
    Task<HealthResponse> CheckAsync(CancellationToken cancellationToken);
}
