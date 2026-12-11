using Microsoft.AspNetCore.Authorization;
using NextGenMinds.Api.Modules.Families.KidMode;

namespace NextGenMinds.Api.Modules.Families.Authorization;

public sealed class NoKidModeHandler(IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<NoKidModeRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        NoKidModeRequirement requirement)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return;
        }

        if (await KidModeCheck.GetStatusAsync(httpContext, context.User) == KidModeStatus.Off)
        {
            context.Succeed(requirement);
        }
    }
}
