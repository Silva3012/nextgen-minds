namespace NextGenMinds.Api.Modules.Quests.Ratings;

public static class RatingRules
{
    public const int MinStars = 1;
    public const int MaxStars = 5;
    public const int MaxCommentLength = 280;

    /// <summary>An unrated library Quest counts as this when ordering, between "ok" (3) and "good" (4) in spirit.</summary>
    public const double UnratedAverage = 3.0;

    /// <summary>A Quest with at least one rating and an average at or below this is never offered.</summary>
    public const double HiddenAtOrBelow = 2.0;
}
