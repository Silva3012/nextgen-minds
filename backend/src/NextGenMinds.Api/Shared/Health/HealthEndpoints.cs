namespace NextGenMinds.Api.Shared.Health;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", async (IHealthService health, CancellationToken cancellationToken) =>
            {
                var response = await health.CheckAsync(cancellationToken);
                return Results.Json(
                    response,
                    statusCode: response.Status == HealthState.Healthy
                        ? StatusCodes.Status200OK
                        : StatusCodes.Status503ServiceUnavailable);
            })
            .WithName("GetHealth")
            .WithTags("Health")
            .Produces<HealthResponse>(StatusCodes.Status200OK)
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable);

        return app;
    }
}
