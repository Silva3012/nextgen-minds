using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using NextGenMinds.Api.Modules.Families.ChildSessions;

namespace NextGenMinds.Api.Modules.Families.Authorization;

/// <summary>
/// Turns the two child-related failures into the responses the contract promises: an adult endpoint called with a
/// child session gets 403 <c>child_session_active</c>; a child endpoint without a complete child session gets 401.
/// Everything else goes to the framework's default handler.
/// </summary>
public sealed class ChildAwareAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        var failed = authorizeResult.AuthorizationFailure?.FailedRequirements ?? [];

        if (authorizeResult.Forbidden && failed.OfType<NoChildSessionRequirement>().Any())
        {
            return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "A grown-up needs to sign in again to use this.",
                    extensions: new Dictionary<string, object?> { ["code"] = ChildSessionErrorCodes.ChildSessionActive })
                .ExecuteAsync(context);
        }

        if (authorizeResult.Forbidden && failed.OfType<ChildSessionRequirement>().Any())
        {
            return _default.HandleAsync(next, context, policy, PolicyAuthorizationResult.Challenge());
        }

        return _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
