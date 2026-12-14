using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Missions.Player;

/// <summary>The mission player's API. Child policy: a child session on top of an adult session of the same family.</summary>
public static class AssignmentEndpoints
{
    public static IEndpointRouteBuilder MapAssignmentEndpoints(this IEndpointRouteBuilder app)
    {
        var assignments = app.MapGroup("/assignments")
            .WithTags("Assignments")
            .RequireAuthorization(AuthPolicies.Child);

        assignments.MapGet("/current", async (MissionPlayerService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetCurrentAsync(cancellationToken);
                if (result.IsFailure)
                {
                    return Failed(result.Error);
                }

                return result.Value is { } view ? Results.Ok(view) : Results.NoContent();
            })
            .WithName("GetCurrentAssignment")
            .Produces<AssignmentView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized);

        assignments.MapGet("/by-quest/{questId:guid}", async (Guid questId, MissionPlayerService service, CancellationToken cancellationToken) =>
            {
                var result = await service.FindByQuestAsync(questId, cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Failed(result.Error);
            })
            .WithName("GetAssignmentByQuest")
            .Produces<AssignmentLookup>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        assignments.MapGet("/{id:guid}", async (Guid id, MissionPlayerService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetAsync(id, cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Failed(result.Error);
            })
            .WithName("GetAssignment")
            .Produces<AssignmentView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        assignments.MapPost("/{id:guid}/missions/{key}/complete", async (Guid id, string key, MissionPlayerService service, CancellationToken cancellationToken) =>
            {
                var result = await service.CompleteAsync(id, key, cancellationToken);
                return result.IsSuccess ? Results.NoContent() : Failed(result.Error);
            })
            .WithName("CompleteMission")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static IResult Failed(AssignmentFailure failure) => failure switch
    {
        AssignmentFailure.NoChild => Results.Unauthorized(),
        AssignmentFailure.MissionNotFound => Problem(
            StatusCodes.Status404NotFound,
            "We could not find that mission.",
            AssignmentErrorCodes.MissionNotFound),
        AssignmentFailure.MissionLocked => Problem(
            StatusCodes.Status409Conflict,
            "Finish the missions before this one first.",
            AssignmentErrorCodes.MissionLocked),
        AssignmentFailure.EvidenceRequired => Problem(
            StatusCodes.Status409Conflict,
            "Add a photo or voice note first.",
            AssignmentErrorCodes.EvidenceRequired),
        _ => Problem(
            StatusCodes.Status404NotFound,
            "We could not find that project.",
            AssignmentErrorCodes.AssignmentNotFound),
    };

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
