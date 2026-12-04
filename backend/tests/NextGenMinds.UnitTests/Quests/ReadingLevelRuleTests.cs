using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class ReadingLevelRuleTests
{
    private readonly ReadingLevelRule _rule = new(QuestFixtures.DefaultOptions);

    private static string Words(int count) => string.Join(' ', Enumerable.Repeat("word", count));

    [Fact]
    public void Evaluate_JuiceLab_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Fact]
    public void Evaluate_StepOfFifteenWordsPerSentenceInTwoSentences_Passes()
    {
        var step = Words(15) + ". " + Words(10) + ".";
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Steps = [step] });

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_StepOverTwentyFiveWords_ReturnsStepTooLong()
    {
        var step = Words(14) + ". " + Words(12) + ".";
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Steps = [step] });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.ReadingStepTooLong, error.Code);
        Assert.Equal("missions[0].steps[0]", error.Path);
    }

    [Fact]
    public void Evaluate_SentenceOverFifteenWords_ReturnsSentenceTooLong()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(1, m => m with { Steps = [Words(16) + "."] });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.ReadingSentenceTooLong, error.Code);
        Assert.Equal("missions[1].steps[0]", error.Path);
    }

    [Fact]
    public void Evaluate_LongStepAndLongSentence_ReturnsBothCodes()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Steps = [Words(30)] });

        Assert.Equal([QuestErrorCodes.ReadingStepTooLong, QuestErrorCodes.ReadingSentenceTooLong], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_LongEvidencePromptSentence_ReturnsSentenceTooLong()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { EvidencePrompt = Words(20) });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal("missions[0].evidencePrompt", error.Path);
    }

    [Fact]
    public void Evaluate_MoneyWithDecimalPoint_IsNotSplitIntoSentences()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Steps = ["Sell each cup for R2.50 and count the coins."] });

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_LimitsSetInOptions_UsesConfiguredLimits()
    {
        var rule = new ReadingLevelRule(Options.Create(new QuestRulesOptions { MaxWordsPerStep = 5, MaxWordsPerSentence = 5 }));

        Assert.Contains(QuestErrorCodes.ReadingStepTooLong, QuestFixtures.Codes(rule.Evaluate(QuestFixtures.JuiceLab())));
    }
}
