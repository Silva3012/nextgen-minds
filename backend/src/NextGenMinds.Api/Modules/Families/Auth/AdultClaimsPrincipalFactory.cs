using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>Puts the family on the sign-in cookie so the tenancy filter knows which family is calling.</summary>
public sealed class AdultClaimsPrincipalFactory(
    UserManager<Adult> userManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<Adult>(userManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Adult user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AppClaimTypes.FamilyId, user.FamilyId.ToString()));
        return identity;
    }
}
