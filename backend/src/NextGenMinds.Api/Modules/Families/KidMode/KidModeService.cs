using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.KidMode;

/// <summary>Turns kid mode on for the signed-in adult's browser.</summary>
public sealed class KidModeService(ICurrentUser currentUser, KidModeCookie cookie)
{
    /// <summary>Returns false when no adult with a family is signed in.</summary>
    public async Task<bool> TurnOnAsync()
    {
        if (currentUser.AdultId is not { } adultId || currentUser.FamilyId is not { } familyId)
        {
            return false;
        }

        await cookie.IssueAsync(familyId, adultId);
        return true;
    }
}
