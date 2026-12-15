namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>Why a rating was not saved. <see cref="Invalid"/> carries the field errors.</summary>
public sealed record RatingFailure(RatingFailureKind Kind, RatingValidation? Validation = null)
{
    public static RatingFailure NotFound { get; } = new(RatingFailureKind.NotFound);

    public static RatingFailure NotFinished { get; } = new(RatingFailureKind.NotFinished);

    public static RatingFailure Invalid(RatingValidation validation) => new(RatingFailureKind.Invalid, validation);
}

public enum RatingFailureKind
{
    /// <summary>No such Quest in this family.</summary>
    NotFound,

    /// <summary>The Quest is the family's, but its project is not finished.</summary>
    NotFinished,

    /// <summary>The stars or the comment are not acceptable.</summary>
    Invalid,
}
