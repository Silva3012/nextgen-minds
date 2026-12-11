using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Http;

namespace NextGenMinds.Api.Modules.Quests.Review;

public static class QuestEndpoints
{
    public static IEndpointRouteBuilder MapQuestEndpoints(this IEndpointRouteBuilder app)
    {
        var quests = app.MapGroup("/quests")
            .WithTags("Quests")
            .RequireAuthorization(AuthPolicies.Child);

        quests.MapGet("/{id:guid}", async (Guid id, QuestReviewService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetAsync(id, cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Failed(result.Error);
            })
            .WithName("GetQuest")
            .Produces<QuestView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        quests.MapPost("/{id:guid}/send", async (Guid id, QuestReviewService service, CancellationToken cancellationToken) =>
            {
                var result = await service.SendAsync(id, cancellationToken);
                return result.IsSuccess ? Results.NoContent() : Failed(result.Error);
            })
            .WithName("SendQuestToParent")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        quests.MapPost("/{id:guid}/regenerate", async (Guid id, QuestRequestService service, CancellationToken cancellationToken) =>
            {
                var result = await service.RegenerateAsync(id, cancellationToken);
                return result.IsSuccess
                    ? Results.Accepted($"/quest-requests/{result.Value}", new QuestRequestCreated(result.Value))
                    : Failed(result.Error);
            })
            .WithName("RegenerateQuest")
            .Produces<QuestRequestCreated>(StatusCodes.Status202Accepted)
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
        QuestRequestFailureKind.QuestNotFound => Problem(
            StatusCodes.Status404NotFound,
            "We could not find that project.",
            QuestRequestErrorCodes.QuestNotFound),
        QuestRequestFailureKind.QuestNotDraft => Problem(
            StatusCodes.Status409Conflict,
            "This project has already been sent or replaced.",
            QuestRequestErrorCodes.QuestNotDraft),
        QuestRequestFailureKind.DailyLimit => Problem(
            StatusCodes.Status429TooManyRequests,
            "That's all the new projects for today. Come back tomorrow!",
            QuestRequestErrorCodes.DailyLimitReached),
        QuestRequestFailureKind.MonthlyCap => Problem(
            StatusCodes.Status429TooManyRequests,
            "We can't make new projects right now. Please try again next month.",
            QuestRequestErrorCodes.MonthlyCapReached),
        _ => ValidationProblems.Create(failure.FieldErrors, failure.FieldCodes),
    };

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
