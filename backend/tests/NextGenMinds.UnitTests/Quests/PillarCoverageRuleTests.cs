using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

/// <summary>Domain rule 2: every Quest covers all four pillars and ends with exactly one Show mission.</summary>
public sealed class PillarCoverageRuleTests
{
    private readonly PillarCoverageRule _rule = new();

    [Fact]
    public void Evaluate_JuiceLab_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Theory]
    [InlineData(Pillar.Create, 1)]
    [InlineData(Pillar.Discover, 0)]
    [InlineData(Pillar.Engineer, 2)]
    public void Evaluate_OnePillarReplaced_ReturnsPillarsMissing(Pillar missing, int index)
    {
        var quest = QuestFixtures.JuiceLab().WithMission(index, m => m with { Pillar = Pillar.Build });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.PillarsMissing, error.Code);
        Assert.Contains(missing.ToString(), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_NoShowMission_ReturnsShowNotExactlyOne()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(5, m => m with { Pillar = Pillar.Build });

        Assert.Equal([QuestErrorCodes.ShowNotExactlyOne], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_TwoShowMissions_ReturnsShowNotExactlyOne()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(4, m => m with { Pillar = Pillar.Show });

        Assert.Equal([QuestErrorCodes.ShowNotExactlyOne], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_ShowMissionNotLastByOrder_ReturnsShowNotLast()
    {
        var quest = QuestFixtures.JuiceLab()
            .WithMission(4, m => m with { Order = 6 })
            .WithMission(5, m => m with { Order = 5 });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.ShowNotLast, error.Code);
        Assert.Equal("missions[5].order", error.Path);
    }

    [Fact]
    public void Evaluate_ShowLastByOrderButListedFirst_IsAllowed()
    {
        // Position in the array does not matter, only the order value.
        var quest = QuestFixtures.JuiceLab();
        quest = quest with { Missions = quest.Missions.Reverse().ToList() };

        Assert.Empty(_rule.Evaluate(quest));
    }
}
