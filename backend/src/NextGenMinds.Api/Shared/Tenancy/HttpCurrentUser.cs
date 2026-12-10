using System.Security.Claims;

namespace NextGenMinds.Api.Shared.Tenancy;

public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? AdultId => ReadGuid(ClaimTypes.NameIdentifier);

    public Guid? FamilyId => ReadGuid(AppClaimTypes.FamilyId);

    private Guid? ReadGuid(string claimType)
    {
        var value = httpContextAccessor.HttpContext?.User.FindFirstValue(claimType);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
