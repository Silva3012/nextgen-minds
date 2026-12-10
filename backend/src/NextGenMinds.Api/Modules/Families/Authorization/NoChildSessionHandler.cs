using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using NextGenMinds.Api.Modules.Families.ChildSessions;

namespace NextGenMinds.Api.Modules.Families.Authorization;

public sealed class NoChildSessionHandler(IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<NoChildSessionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        NoChildSessionRequirement requirement)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return;
        }

        var child = await httpContext.AuthenticateAsync(ChildSessionAuth.Scheme);
        if (!child.Succeeded)
        {
            context.Succeed(requirement);
        }
    }
}
