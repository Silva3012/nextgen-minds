using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.UnitTests.Quests.Requests;

public sealed class QuestRequestValidatorTests
{
    private readonly QuestRequestValidator _validator = new(new BlockedTermScreen(QuestFixtures.Data.BlockedTerms));

    private static CreateQuestRequest Valid(
        string[]? interests = null,
        string? noticed = null,
        int sessions = 6,
        int minutes = 45) =>
        new(interests ?? ["football", "music"], noticed, sessions, minutes);

    [Fact]
    public void Validate_PickedInterestsWithDefaults_IsValid() => Assert.True(_validator.Validate(Valid()).IsValid);

    [Fact]
    public void Validate_OnlyNoticedText_IsValid() =>
        Assert.True(_validator.Validate(Valid(interests: [], noticed: "how ants find sugar")).IsValid);

    [Fact]
    public void Validate_NullInterestsAndNoText_RequiresSomething()
    {
        var result = _validator.Validate(new CreateQuestRequest(null, "   ", 6, 45));

        Assert.Equal(QuestRequestErrorCodes.InterestsRequired, result.Codes[QuestRequestFields.Interests]);
    }

    [Fact]
    public void Validate_FourInterests_IsTooMany()
    {
        var result = _validator.Validate(Valid(interests: ["football", "music", "animals", "food"]));

        Assert.Equal(QuestRequestErrorCodes.InterestsTooMany, result.Codes[QuestRequestFields.Interests]);
    }

    [Theory]
    [InlineData("Football")]
    [InlineData("cooking")]
    [InlineData("")]
    public void Validate_NotOnTheList_IsUnknown(string key)
    {
        var result = _validator.Validate(Valid(interests: [key]));

        Assert.Equal(QuestRequestErrorCodes.InterestUnknown, result.Codes[QuestRequestFields.Interests]);
    }

    [Fact]
    public void Validate_SameInterestTwice_IsRefused() =>
        Assert.False(_validator.Validate(Valid(interests: ["music", "music"])).IsValid);

    [Fact]
    public void Validate_NoticedTextTooLong_HasItsOwnCode()
    {
        var result = _validator.Validate(Valid(noticed: new string('a', QuestRequestBounds.MaxNoticedLength + 1)));

        Assert.Equal(QuestRequestErrorCodes.NoticedTooLong, result.Codes[QuestRequestFields.Noticed]);
    }

    [Fact]
    public void Validate_NoticedTextWithBlockedTerm_HasNoticedNotAllowed()
    {
        var term = QuestFixtures.Data.BlockedTerms.First();

        var result = _validator.Validate(Valid(noticed: $"I like {term}"));

        Assert.Equal(QuestRequestErrorCodes.NoticedNotAllowed, result.Codes[QuestRequestFields.Noticed]);
        Assert.DoesNotContain(term, result.Errors[QuestRequestFields.Noticed][0], StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(QuestRequestBounds.MinSessions - 1, 45, QuestRequestFields.Sessions)]
    [InlineData(QuestRequestBounds.MaxSessions + 1, 45, QuestRequestFields.Sessions)]
    [InlineData(6, QuestRequestBounds.MinMinutesPerSession - 1, QuestRequestFields.MinutesPerSession)]
    [InlineData(6, QuestRequestBounds.MaxMinutesPerSession + 1, QuestRequestFields.MinutesPerSession)]
    public void Validate_SessionsOrMinutesOutOfRange_FailsThatField(int sessions, int minutes, string field)
    {
        var result = _validator.Validate(Valid(sessions: sessions, minutes: minutes));

        Assert.True(result.Errors.ContainsKey(field));
    }

    [Theory]
    [InlineData(QuestRequestBounds.MinSessions, QuestRequestBounds.MinMinutesPerSession)]
    [InlineData(QuestRequestBounds.MaxSessions, QuestRequestBounds.MaxMinutesPerSession)]
    public void Validate_BoundsThemselves_AreValid(int sessions, int minutes) =>
        Assert.True(_validator.Validate(Valid(sessions: sessions, minutes: minutes)).IsValid);
}
