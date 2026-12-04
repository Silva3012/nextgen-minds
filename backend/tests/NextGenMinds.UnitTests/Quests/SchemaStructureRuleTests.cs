using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class SchemaStructureRuleTests
{
    private readonly SchemaStructureRule _rule = new();

    [Fact]
    public void Evaluate_JuiceLab_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Fact]
    public void Evaluate_DuplicateMissionKey_ReturnsDuplicateKey()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(1, m => m with { Key = "m1" });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.SchemaDuplicateMissionKey, error.Code);
        Assert.Equal("missions[1].key", error.Path);
    }

    [Fact]
    public void Evaluate_OrderHasGap_ReturnsOrderInvalid()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(5, m => m with { Order = 9 });

        Assert.Equal([QuestErrorCodes.SchemaOrderInvalid], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_OrderRepeated_ReturnsOrderInvalid()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(1, m => m with { Order = 1 });

        Assert.Equal([QuestErrorCodes.SchemaOrderInvalid], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_ZeroMinutes_ReturnsNotPositive()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Minutes = 0 });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.SchemaNotPositive, error.Code);
        Assert.Equal("missions[0].minutes", error.Path);
    }

    [Fact]
    public void Evaluate_ZeroSessions_ReturnsNotPositive()
    {
        var quest = QuestFixtures.JuiceLab() with { Sessions = 0 };

        Assert.Contains(QuestErrorCodes.SchemaNotPositive, QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_NoSteps_ReturnsEmptyList()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Steps = [] });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.SchemaEmptyList, error.Code);
        Assert.Equal("missions[0].steps", error.Path);
    }

    [Fact]
    public void Evaluate_NoMissions_ReturnsEmptyList()
    {
        var quest = QuestFixtures.JuiceLab() with { Missions = [] };

        Assert.Contains(QuestErrorCodes.SchemaEmptyList, QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_BlankTitle_ReturnsBlankText()
    {
        var quest = QuestFixtures.JuiceLab() with { Title = "  " };

        Assert.Equal([QuestErrorCodes.SchemaBlankText], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_NegativeMaterialCost_ReturnsNegativeCost()
    {
        var quest = QuestFixtures.JuiceLab() with { Materials = [new("paper", -1m)] };

        Assert.Equal([QuestErrorCodes.SchemaNegativeCost], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_WrongAgeBand_ReturnsUnsupportedAgeBand()
    {
        var quest = QuestFixtures.JuiceLab() with { AgeBand = "5-8" };

        Assert.Equal([QuestErrorCodes.SchemaUnsupportedAgeBand], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }
}
