using NextGenMinds.Api.Modules.Quests.Ratings;
using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.UnitTests.Quests.Ratings;

public sealed class RatingValidatorTests
{
    private readonly RatingValidator _validator = new(new BlockedTermScreen(QuestFixtures.Data.BlockedTerms));

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Validate_StarsInRange_IsValid(int stars)
    {
        var result = _validator.Validate(new SaveRatingRequest(stars, null));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Validate_StarsOutOfRange_FailsWithTheStarsCode(int stars)
    {
        var result = _validator.Validate(new SaveRatingRequest(stars, null));

        Assert.False(result.IsValid);
        Assert.Equal(RatingErrorCodes.StarsOutOfRange, result.Codes[RatingFields.Stars]);
    }

    [Fact]
    public void Validate_CommentOfExactlyTheMaximum_IsValid()
    {
        var result = _validator.Validate(new SaveRatingRequest(4, new string('a', RatingRules.MaxCommentLength)));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_CommentOverTheMaximum_FailsWithTooLong()
    {
        var result = _validator.Validate(new SaveRatingRequest(4, new string('a', RatingRules.MaxCommentLength + 1)));

        Assert.Equal(RatingErrorCodes.CommentTooLong, result.Codes[RatingFields.Comment]);
    }

    [Fact]
    public void Validate_CommentWithOnlySpacesAround_IsMeasuredTrimmed()
    {
        var padded = "  " + new string('a', RatingRules.MaxCommentLength) + "  ";

        Assert.True(_validator.Validate(new SaveRatingRequest(4, padded)).IsValid);
    }

    [Fact]
    public void Validate_CommentWithDigits_IsValid()
    {
        var result = _validator.Validate(new SaveRatingRequest(4, "It took 3 sessions and we loved it."));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("Write to me at mum@example.com")]
    [InlineData("See https://example.com/photos")]
    [InlineData("Look at www.example.org")]
    [InlineData("juice.co.za had the cups")]
    [InlineData("full width ＠ sign")]
    public void Validate_CommentWithEmailOrLink_FailsWithContactDetails(string comment)
    {
        var result = _validator.Validate(new SaveRatingRequest(4, comment));

        Assert.Equal(RatingErrorCodes.CommentContactDetails, result.Codes[RatingFields.Comment]);
    }

    [Fact]
    public void Validate_CommentWithABlockedTerm_FailsWithNotAllowed()
    {
        var blocked = QuestFixtures.Data.BlockedTerms.First();

        var result = _validator.Validate(new SaveRatingRequest(4, $"They wanted to try {blocked} next"));

        Assert.Equal(RatingErrorCodes.CommentNotAllowed, result.Codes[RatingFields.Comment]);
    }

    [Fact]
    public void Validate_BadStarsAndBadComment_ReportsBoth()
    {
        var result = _validator.Validate(new SaveRatingRequest(9, "mail me@example.com"));

        Assert.Equal(2, result.Errors.Count);
    }
}
