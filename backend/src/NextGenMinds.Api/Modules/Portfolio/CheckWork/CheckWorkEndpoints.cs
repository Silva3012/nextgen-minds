using NextGenMinds.Api.Modules.Families;

namespace NextGenMinds.Api.Modules.Portfolio.CheckWork;

/// <summary>
/// The parent's Check work API. Adult policy: it refuses a child session and kid mode with a 403, so a child can never
/// confirm their own work.
/// </summary>
public static class CheckWorkEndpoints
{
    public static IEndpointRouteBuilder MapCheckWorkEndpoints(this IEndpointRouteBuilder app)
    {
        var checkWork = app.MapGroup("/parent/check-work")
            .WithTags("CheckWork")
            .RequireAuthorization(AuthPolicies.Adult);

        checkWork.MapGet("/", async (CheckWorkService service, CancellationToken cancellationToken) =>
                Results.Ok(await service.ListAsync(cancellationToken)))
            .WithName("ListCheckWork")
            .Produces<IReadOnlyList<CheckWorkItem>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        checkWork.MapGet("/count", async (CheckWorkService service, CancellationToken cancellationToken) =>
                Results.Ok(await service.CountAsync(cancellationToken)))
            .WithName("CountCheckWork")
            .Produces<CheckWorkCount>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        checkWork.MapPost("/confirm", async (ConfirmMissionRequest request, CheckWorkService service, CancellationToken cancellationToken) =>
            {
                var result = await service.ConfirmAsync(request, cancellationToken);
                return result.IsSuccess ? Results.NoContent() : Failed(result.Error);
            })
            .WithName("ConfirmMission")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static IResult Failed(ConfirmFailure failure) => failure switch
    {
        ConfirmFailure.NoAdult => Results.Unauthorized(),
        ConfirmFailure.NotAPillarMission => Problem(
            StatusCodes.Status409Conflict,
            "The Show mission does not count toward a pillar level.",
            CheckWorkErrorCodes.NotAPillarMission),
        ConfirmFailure.MissionNotFinished => Problem(
            StatusCodes.Status409Conflict,
            "This mission is not finished yet, or it has no photo or voice note.",
            CheckWorkErrorCodes.MissionNotFinished),
        _ => Problem(
            StatusCodes.Status404NotFound,
            "We could not find that mission.",
            CheckWorkErrorCodes.MissionNotFound),
    };

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
