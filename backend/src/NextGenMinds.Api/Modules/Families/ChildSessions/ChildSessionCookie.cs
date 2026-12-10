using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.ChildSessions;

/// <summary>Issues and clears the short-lived child cookie. The only place that touches the child scheme's sign-in.</summary>
public sealed class ChildSessionCookie(IHttpContextAccessor httpContextAccessor)
{
    public Task IssueAsync(Guid childId, Guid familyId)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(AppClaimTypes.ChildId, childId.ToString()),
                new Claim(AppClaimTypes.FamilyId, familyId.ToString()),
            ],
            ChildSessionAuth.Scheme);
        var properties = new AuthenticationProperties { IsPersistent = false, AllowRefresh = true };
        return Context.SignInAsync(ChildSessionAuth.Scheme, new ClaimsPrincipal(identity), properties);
    }

    public Task ClearAsync() => Context.SignOutAsync(ChildSessionAuth.Scheme);

    private HttpContext Context =>
        httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No HTTP request is active.");
}
