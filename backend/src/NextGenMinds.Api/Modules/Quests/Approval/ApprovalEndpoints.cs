using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Approval;

/// <summary>
/// The parent's inbox. It is its own route group, apart from the child's <c>/quests</c>, because it is a different actor with
/// a different policy: the default Adult policy refuses a child session and kid mode with a 403.
/// </summary>
public static class ApprovalEndpoints
{
    public static IEndpointRouteBuilder MapApprovalEndpoints(this IEndpointRouteBuilder app)
    {
        var approvals = app.MapGroup("/approvals")
            .WithTags("Approvals")
            .RequireAuthorization(AuthPolicies.Adult);

        approvals.MapGet("/", async (ApprovalService service, CancellationToken cancellationToken) =>
                Results.Ok(await service.ListAsync(cancellationToken)))
            .WithName("ListApprovals")
            .Produces<IReadOnlyList<PendingApproval>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        approvals.MapPost("/{questId:guid}/approve", async (Guid questId, ApprovalService service, CancellationToken cancellationToken) =>
                Answer(await service.ApproveAsync(questId, cancellationToken)))
            .WithName("ApproveQuest")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        approvals.MapPost("/{questId:guid}/reject", async (Guid questId, ApprovalService service, CancellationToken cancellationToken) =>
                Answer(await service.RejectAsync(questId, cancellationToken)))
            .WithName("RejectQuest")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static IResult Answer(Result<Guid, ApprovalFailure> result) =>
        result.IsSuccess ? Results.NoContent() : result.Error switch
        {
            ApprovalFailure.NotFound => Problem(
                StatusCodes.Status404NotFound,
                "We could not find that project.",
                ApprovalErrorCodes.QuestNotFound),
            _ => Problem(
                StatusCodes.Status409Conflict,
                "This project has already been answered.",
                ApprovalErrorCodes.QuestNotAwaitingApproval),
        };

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
