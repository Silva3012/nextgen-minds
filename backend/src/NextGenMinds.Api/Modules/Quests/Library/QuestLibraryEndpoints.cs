using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Http;

namespace NextGenMinds.Api.Modules.Quests.Library;

public static class QuestLibraryEndpoints
{
    public static IEndpointRouteBuilder MapQuestLibraryEndpoints(this IEndpointRouteBuilder app)
    {
        var library = app.MapGroup("/quest-library")
            .WithTags("Quest library")
            .RequireAuthorization(AuthPolicies.Child);

        library.MapPost("/match", async (CreateQuestRequest request, QuestLibraryService service, CancellationToken cancellationToken) =>
            {
                var result = await service.MatchAsync(request, cancellationToken);
                if (result.IsSuccess)
                {
                    return result.Value is { } offer ? Results.Ok(offer) : Results.NoContent();
                }

                return Failed(result.Error);
            })
            .WithName("MatchLibraryQuest")
            .Produces<LibraryOffer>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        library.MapPost(
                "/{libraryQuestId:guid}/use",
                async (Guid libraryQuestId, UseLibraryQuestRequest request, QuestLibraryService service, CancellationToken cancellationToken) =>
                {
                    var result = await service.UseAsync(libraryQuestId, request, cancellationToken);
                    return result.IsSuccess
                        ? Results.Created($"/quests/{result.Value}", new LibraryQuestCopied(result.Value))
                        : Failed(result.Error);
                })
            .WithName("UseLibraryQuest")
            .Produces<LibraryQuestCopied>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return app;
    }

    private static IResult Failed(QuestRequestFailure failure) => failure.Kind switch
    {
        QuestRequestFailureKind.NoChild => Results.Unauthorized(),
        QuestRequestFailureKind.LibraryQuestNotFound => Problem(
            StatusCodes.Status404NotFound,
            "That project is not there any more.",
            QuestRequestErrorCodes.LibraryQuestNotFound),
        QuestRequestFailureKind.LibraryQuestInvalid => Problem(
            StatusCodes.Status409Conflict,
            "We can't use that project. Let's make a new one.",
            QuestRequestErrorCodes.LibraryQuestInvalid),
        QuestRequestFailureKind.DailyLimit => Problem(
            StatusCodes.Status429TooManyRequests,
            "That's all the new projects for today. Come back tomorrow!",
            QuestRequestErrorCodes.DailyLimitReached),
        _ => ValidationProblems.Create(failure.FieldErrors, failure.FieldCodes),
    };

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
