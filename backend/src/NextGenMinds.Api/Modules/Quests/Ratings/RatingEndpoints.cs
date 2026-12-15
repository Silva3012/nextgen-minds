using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Shared.Http;

namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>
/// The parent's ratings. Both routes are Adult-only: a child session and kid mode get a 403, and ratings never reach a child.
/// The write is a PUT, not a POST: a family has one rating per Quest, so saving again replaces it and the call is idempotent.
/// </summary>
public static class RatingEndpoints
{
    public static IEndpointRouteBuilder MapRatingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/parent/ratings", async (QuestRatingService service, CancellationToken cancellationToken) =>
                Results.Ok(await service.ListAsync(cancellationToken)))
            .WithTags("Ratings")
            .WithName("ListRatableProjects")
            .RequireAuthorization(AuthPolicies.Adult)
            .Produces<IReadOnlyList<RatableProject>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        app.MapPut(
                "/quests/{questId:guid}/rating",
                async (Guid questId, SaveRatingRequest request, QuestRatingService service, CancellationToken cancellationToken) =>
                {
                    var result = await service.SaveAsync(questId, request, cancellationToken);
                    return result.IsSuccess ? Results.NoContent() : Failed(result.Error);
                })
            .WithTags("Ratings")
            .WithName("RateQuest")
            .RequireAuthorization(AuthPolicies.Adult)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static IResult Failed(RatingFailure failure) => failure.Kind switch
    {
        RatingFailureKind.NotFound => Problem(StatusCodes.Status404NotFound, "We could not find that project.", RatingErrorCodes.QuestNotFound),
        RatingFailureKind.NotFinished => Problem(
            StatusCodes.Status409Conflict,
            "You can rate a project once your child has finished it.",
            RatingErrorCodes.ProjectNotFinished),
        _ => ValidationProblems.Create(failure.Validation!.Errors, failure.Validation.Codes),
    };

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
