using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.KidMode;

/// <summary>
/// The one place that decides whether adult-only endpoints are locked. A valid child cookie always locks them.
/// A kid-mode marker locks them only when it names the same family and adult as the signed-in adult; a marker for
/// anyone else is ignored (not treated as present), so another account's leftover cookie cannot lock this adult out,
/// and since a marker can only ever take access away, ignoring it can never grant any.
/// </summary>
public static class KidModeCheck
{
    public static async Task<KidModeStatus> GetStatusAsync(HttpContext httpContext, ClaimsPrincipal adult)
    {
        var child = await httpContext.AuthenticateAsync(ChildSessionAuth.Scheme);
        if (child.Succeeded)
        {
            return KidModeStatus.ChildSessionActive;
        }

        var marker = await httpContext.AuthenticateAsync(KidModeAuth.Scheme);
        if (!marker.Succeeded)
        {
            return KidModeStatus.Off;
        }

        var adultIdentity = adult.Identities.FirstOrDefault(
            identity => identity.IsAuthenticated && identity.HasClaim(c => c.Type == ClaimTypes.NameIdentifier));
        var sameAdult = adultIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value is { } adultId
            && adultId == marker.Principal.FindFirst(AppClaimTypes.AdultId)?.Value;
        var sameFamily = adultIdentity?.FindFirst(AppClaimTypes.FamilyId)?.Value is { } familyId
            && familyId == marker.Principal.FindFirst(AppClaimTypes.FamilyId)?.Value;

        return sameAdult && sameFamily ? KidModeStatus.KidModeOn : KidModeStatus.Off;
    }
}
