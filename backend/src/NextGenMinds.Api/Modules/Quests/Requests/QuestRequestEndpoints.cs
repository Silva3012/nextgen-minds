using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Shared.Http;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.Api.Modules.Quests.Requests;

public static class QuestRequestEndpoints
{
    public static IEndpointRouteBuilder MapQuestRequestEndpoints(this IEndpointRouteBuilder app)
    {
        var requests = app.MapGroup("/quest-requests")
            .WithTags("Quest requests")
            .RequireAuthorization(AuthPolicies.Child);

        requests.MapPost("/", async (CreateQuestRequest request, QuestRequestService service, CancellationToken cancellationToken) =>
            {
                var result = await service.CreateAsync(request, cancellationToken);
                if (result.IsSuccess)
                {
                    return Results.Accepted($"/quest-requests/{result.Value}", new QuestRequestCreated(result.Value));
                }

                return QuestLimitProblems.For(result.Error.Kind) ?? (result.Error.Kind == QuestRequestFailureKind.NoChild
                    ? Results.Unauthorized()
                    : ValidationProblems.Create(result.Error.FieldErrors, result.Error.FieldCodes));
            })
            .RequireRateLimiting(RateLimitPolicies.QuestRequests)
            .WithName("CreateQuestRequest")
            .Produces<QuestRequestCreated>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        requests.MapGet("/interests", () => Results.Ok(QuestInterests.All))
            .WithName("ListQuestInterests")
            .Produces<IReadOnlyList<InterestOption>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        requests.MapGet("/{id:guid}", async (Guid id, QuestRequestService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetStatusAsync(id, cancellationToken);
                if (result.IsSuccess)
                {
                    return Results.Ok(result.Value);
                }

                return result.Error.Kind == QuestRequestFailureKind.NoChild
                    ? Results.Unauthorized()
                    : Problem(
                        StatusCodes.Status404NotFound,
                        "We could not find that project.",
                        QuestRequestErrorCodes.NotFound);
            })
            .WithName("GetQuestRequest")
            .Produces<QuestRequestStatusResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
