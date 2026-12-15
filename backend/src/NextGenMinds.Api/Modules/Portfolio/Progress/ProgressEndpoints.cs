using NextGenMinds.Api.Modules.Families;

namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>
/// Levels and badges. The child reads their own under the Child policy; a parent reads one of their children's under the
/// Adult policy (which refuses a child session and kid mode with a 403).
/// </summary>
public static class ProgressEndpoints
{
    public const string ChildNotFoundCode = "child_not_found";

    public static IEndpointRouteBuilder MapProgressEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/me/progress", async (ProgressService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetForCurrentChildAsync(cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Results.Unauthorized();
            })
            .WithTags("Progress")
            .RequireAuthorization(AuthPolicies.Child)
            .WithName("GetMyProgress")
            .Produces<ProgressView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapGet("/parent/children/{childId:guid}/progress", async (Guid childId, ProgressService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetForChildAsync(childId, cancellationToken);
                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "We could not find that child.",
                        extensions: new Dictionary<string, object?> { ["code"] = ChildNotFoundCode });
            })
            .WithTags("Progress")
            .RequireAuthorization(AuthPolicies.Adult)
            .WithName("GetChildProgress")
            .Produces<ProgressView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
