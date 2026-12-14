using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Shared.Safety;
using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class ReflectionScreenTests
{
    private readonly ReflectionScreen _screen = new(new BlockedTermScreen(QuestFixtures.Data.BlockedTerms));

    [Theory]
    [InlineData("The paper turned brown and it smelled sweet")]
    [InlineData("I did not know a lemon could do that!")]
    [InlineData("My gran sorts her spice shelf. Then she tastes it.")]
    public void Check_HarmlessText_ReturnsNull(string text) => Assert.Null(_screen.Check(text));

    [Theory]
    [InlineData("call 0821234567")]
    [InlineData("I used 2 cups")]
    [InlineData("１２３ is my number")]
    [InlineData("mail me at sipho@example.com")]
    [InlineData("mail me at sipho＠example")]
    [InlineData("go to https://example.org")]
    [InlineData("go to HTTP://x")]
    [InlineData("go to www.example")]
    [InlineData("visit my-page.com")]
    [InlineData("visit cool.co.za now")]
    public void Check_DigitsEmailsAndLinks_ReturnsPersonalDetailsCode(string text) =>
        Assert.Equal(EvidenceErrorCodes.ReflectionPersonalDetails, _screen.Check(text));

    [Theory]
    [InlineData("It ended. Then we ate.")]
    [InlineData("I said hi.Then I ran")]
    public void Check_FullStopsInOrdinarySentences_AreNotTakenForLinks(string text) => Assert.Null(_screen.Check(text));

    [Fact]
    public void Check_EveryBlockedTerm_ReturnsNotAllowedCode()
    {
        foreach (var term in QuestFixtures.Data.BlockedTerms)
        {
            Assert.Equal(EvidenceErrorCodes.ReflectionNotAllowed, _screen.Check($"I noticed a {term} at home"));
        }
    }

    [Fact]
    public void Check_BlockedTermWithJoiner_ReturnsNotAllowedCode()
    {
        var term = QuestFixtures.Data.BlockedTerms.First(t => !t.Contains(' ', StringComparison.Ordinal));

        Assert.Equal(EvidenceErrorCodes.ReflectionNotAllowed, _screen.Check($"it was {term.ToUpperInvariant()}-ish"));
    }
}
