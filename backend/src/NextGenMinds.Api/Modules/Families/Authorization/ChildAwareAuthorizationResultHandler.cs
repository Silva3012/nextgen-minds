using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Modules.Families.KidMode;

namespace NextGenMinds.Api.Modules.Families.Authorization;

/// <summary>
/// Turns the child-related failures into the responses the contract promises: an adult endpoint called with a
/// child session gets 403 <c>child_session_active</c>, or <c>kid_mode_on</c> when only the kid-mode marker is present; a child endpoint without a complete child session gets 401.
/// Everything else goes to the framework's default handler.
/// </summary>
public sealed class ChildAwareAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        var failed = authorizeResult.AuthorizationFailure?.FailedRequirements ?? [];

        if (authorizeResult.Forbidden && failed.OfType<NoKidModeRequirement>().Any())
        {
            var code = await KidModeCheck.GetStatusAsync(context, context.User) switch
            {
                KidModeStatus.ChildSessionActive => ChildSessionErrorCodes.ChildSessionActive,
                KidModeStatus.KidModeOn => ChildSessionErrorCodes.KidModeOn,
                _ => null,
            };

            if (code is not null)
            {
                await Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "A grown-up needs to sign in again to use this.",
                        extensions: new Dictionary<string, object?> { ["code"] = code })
                    .ExecuteAsync(context);
                return;
            }
        }

        if (authorizeResult.Forbidden && failed.OfType<ChildSessionRequirement>().Any())
        {
            await _default.HandleAsync(next, context, policy, PolicyAuthorizationResult.Challenge());
            return;
        }

        await _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
