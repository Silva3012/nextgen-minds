using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.KidMode;

/// <summary>Turns kid mode on for the signed-in adult's browser.</summary>
public sealed class KidModeService(ICurrentUser currentUser, KidModeCookie cookie)
{
    /// <summary>Fails with <see cref="KidModeFailure.NotSignedIn"/> when no adult with a family is signed in.</summary>
    public async Task<Result<bool, KidModeFailure>> TurnOnAsync()
    {
        if (currentUser.AdultId is not { } adultId || currentUser.FamilyId is not { } familyId)
        {
            return Result<bool, KidModeFailure>.Failure(KidModeFailure.NotSignedIn);
        }

        await cookie.IssueAsync(familyId, adultId);
        return Result<bool, KidModeFailure>.Success(true);
    }
}
