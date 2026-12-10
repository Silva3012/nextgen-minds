using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.Authorization;

public sealed class ChildSessionHandler : AuthorizationHandler<ChildSessionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ChildSessionRequirement requirement)
    {
        var identities = context.User.Identities.Where(identity => identity.IsAuthenticated).ToList();
        var adultFamily = identities
            .Where(identity => identity.HasClaim(c => c.Type == ClaimTypes.NameIdentifier))
            .Select(identity => identity.FindFirst(AppClaimTypes.FamilyId)?.Value)
            .FirstOrDefault();
        var child = identities.FirstOrDefault(identity => identity.AuthenticationType == ChildSessionAuth.Scheme);
        var childFamily = child?.FindFirst(AppClaimTypes.FamilyId)?.Value;

        if (adultFamily is not null
            && childFamily == adultFamily
            && child!.HasClaim(c => c.Type == AppClaimTypes.ChildId))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
