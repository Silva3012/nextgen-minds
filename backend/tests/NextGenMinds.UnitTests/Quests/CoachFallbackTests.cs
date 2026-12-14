using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

public sealed class CoachFallbackTests
{
    public static TheoryData<Pillar> AllPillars => new(Enum.GetValues<Pillar>());

    [Theory]
    [MemberData(nameof(AllPillars))]
    public void For_EveryPillar_GivesAFixedQuestionThatPassesTheCoachRules(Pillar pillar)
    {
        var quest = QuestFixtures.JuiceLabV2().WithMission(0, m => m with { Pillar = pillar, CoachQuestion = CoachFallback.For(pillar) });

        var rules = QuestFixtures.AllRules().Where(r => r.GetType().Name.StartsWith("CoachQuestion", StringComparison.Ordinal)
            || r is NextGenMinds.Api.Modules.Quests.Validation.Rules.ReadingLevelRule
            || r is NextGenMinds.Api.Modules.Quests.Validation.Rules.BlockedActivitiesRule);

        Assert.All(rules, rule => Assert.Empty(rule.Evaluate(quest)));
    }

    [Fact]
    public void For_FivePillars_GivesFiveDifferentQuestions() =>
        Assert.Equal(5, Enum.GetValues<Pillar>().Select(CoachFallback.For).Distinct().Count());

    [Fact]
    public void For_MissionWithoutAQuestion_UsesItsPillarFallback()
    {
        var mission = QuestFixtures.JuiceLab().Missions[1];

        Assert.Null(mission.CoachQuestion);
        Assert.Equal(CoachFallback.For(mission.Pillar), CoachFallback.For(mission));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void For_MissionWithABlankQuestion_UsesItsPillarFallback(string? blank)
    {
        var mission = QuestFixtures.JuiceLabV2().Missions[0] with { CoachQuestion = blank };

        Assert.Equal(CoachFallback.For(mission.Pillar), CoachFallback.For(mission));
    }

    [Fact]
    public void For_MissionWithItsOwnQuestion_KeepsIt()
    {
        var mission = QuestFixtures.JuiceLabV2().Missions[0];

        Assert.Equal(mission.CoachQuestion, CoachFallback.For(mission));
    }
}
