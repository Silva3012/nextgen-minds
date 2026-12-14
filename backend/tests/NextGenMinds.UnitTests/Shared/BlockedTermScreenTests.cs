using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Safety;
using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Shared;

public sealed class BlockedTermScreenTests
{
    private readonly BlockedTermScreen _screen = new(QuestFixtures.Data.BlockedTerms);

    [Theory]
    [InlineData("my dog likes to chase the ball")]
    [InlineData("the way my gran sorts the spice shelf")]
    [InlineData("")]
    public void IsAllowed_HarmlessText_ReturnsTrue(string text) => Assert.True(_screen.IsAllowed(text));

    [Fact]
    public void IsAllowed_EveryBlockedTerm_ReturnsFalse()
    {
        foreach (var term in QuestFixtures.Data.BlockedTerms)
        {
            Assert.False(_screen.IsAllowed($"I noticed a {term} at home"), term);
        }
    }

    [Fact]
    public void IsAllowed_EveryPickableInterest_ReturnsTrue()
    {
        // A pickable interest that hit a blocked term could never make a Quest.
        foreach (var interest in QuestInterests.All)
        {
            Assert.True(_screen.IsAllowed(interest.Label), interest.Key);
        }
    }

    [Fact]
    public void IsAllowed_BlockedTermInCapitalsWithJoiner_ReturnsFalse()
    {
        var term = QuestFixtures.Data.BlockedTerms.First();

        Assert.False(_screen.IsAllowed(term.ToUpperInvariant().Replace(' ', '-')));
    }

    [Fact]
    public void IsAllowed_BlockedTermInsideAnotherWord_ReturnsTrue()
    {
        // "stove" is blocked as a whole word only; "stoveless" is not the same word.
        Assert.True(_screen.IsAllowed("stovelessness is a made up word"));
    }
}
