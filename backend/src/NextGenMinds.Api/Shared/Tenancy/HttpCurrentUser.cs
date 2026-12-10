using System.Security.Claims;
using NextGenMinds.Api.Modules.Families.ChildSessions;

namespace NextGenMinds.Api.Shared.Tenancy;

/// <summary>
/// Reads the current user from <c>HttpContext.User</c>. On a Child-policy endpoint that principal holds two identities
/// (adult and child), so each value is read from the identity that owns it, never from "the first claim found".
/// </summary>
public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? AdultId => ParseGuid(AdultIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value);

    public Guid? FamilyId => ParseGuid(AdultIdentity?.FindFirst(AppClaimTypes.FamilyId)?.Value);

    public Guid? ChildId => ParseGuid(
        httpContextAccessor.HttpContext?.User.Identities
            .FirstOrDefault(identity => identity.IsAuthenticated && identity.AuthenticationType == ChildSessionAuth.Scheme)
            ?.FindFirst(AppClaimTypes.ChildId)?.Value);

    private ClaimsIdentity? AdultIdentity =>
        httpContextAccessor.HttpContext?.User.Identities
            .FirstOrDefault(identity => identity.IsAuthenticated && identity.HasClaim(c => c.Type == ClaimTypes.NameIdentifier));

    private static Guid? ParseGuid(string? value) => Guid.TryParse(value, out var id) ? id : null;
}
