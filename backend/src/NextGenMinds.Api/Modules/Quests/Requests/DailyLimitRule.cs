namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>The arithmetic of the two daily limits, apart from the database so it can be tested on its own.</summary>
public static class DailyLimitRule
{
    /// <summary>
    /// The child's own limit is checked first (it is the more specific answer); the family's second. Both count the same
    /// requests: new ones, regenerations and library copies, failed ones included.
    /// </summary>
    public static DailyLimitStatus Evaluate(int childRequestsToday, int familyRequestsToday, int perChildLimit, int perFamilyLimit)
    {
        if (childRequestsToday >= perChildLimit)
        {
            return DailyLimitStatus.ChildReached;
        }

        return familyRequestsToday >= perFamilyLimit ? DailyLimitStatus.FamilyReached : DailyLimitStatus.Open;
    }
}
