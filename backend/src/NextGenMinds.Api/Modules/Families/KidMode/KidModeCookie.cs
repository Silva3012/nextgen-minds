using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.KidMode;

/// <summary>Issues and clears the kid-mode marker. The only place that touches the KidMode scheme's sign-in.</summary>
public sealed class KidModeCookie(IHttpContextAccessor httpContextAccessor)
{
    public Task IssueAsync(Guid familyId, Guid adultId)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(AppClaimTypes.FamilyId, familyId.ToString()),
                new Claim(AppClaimTypes.AdultId, adultId.ToString()),
            ],
            KidModeAuth.Scheme);
        var properties = new AuthenticationProperties { IsPersistent = true, AllowRefresh = true };
        return Context.SignInAsync(KidModeAuth.Scheme, new ClaimsPrincipal(identity), properties);
    }

    public Task ClearAsync() => Context.SignOutAsync(KidModeAuth.Scheme);

    private HttpContext Context =>
        httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No HTTP request is active.");
}
