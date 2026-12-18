namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Where a child stands against the two daily Quest limits (D-024, D-030).</summary>
public enum DailyLimitStatus
{
    /// <summary>Neither limit is reached.</summary>
    Open,

    /// <summary>The child has made all their own requests for the day.</summary>
    ChildReached,

    /// <summary>The family has made all its requests for the day, whoever asked.</summary>
    FamilyReached,
}
