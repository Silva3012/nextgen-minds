using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class MaterialsRuleTests
{
    private readonly MaterialsRule _rule = new(QuestFixtures.Data, QuestFixtures.DefaultOptions);

    [Fact]
    public void Evaluate_JuiceLab_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Theory]
    [InlineData("  Cardboard   BOX ")]
    [InlineData("pencils")]
    [InlineData("Scissors")]
    [InlineData("jars")]
    [InlineData("Lemons")]
    public void Evaluate_AllowedItemWithDifferentCaseOrPlural_Passes(string item)
    {
        var quest = QuestFixtures.JuiceLab() with { Materials = [new(item, 0m)] };

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_ItemNotOnAllowlist_ReturnsMaterialsNotAllowedWithPath()
    {
        var quest = QuestFixtures.JuiceLab() with { Materials = [new("paper", 5m), new("Arduino kit", 40m)] };

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.MaterialsNotAllowed, error.Code);
        Assert.Equal("materials[1].item", error.Path);
    }

    [Fact]
    public void Evaluate_CostExactlyAtLimit_Passes()
    {
        var quest = QuestFixtures.JuiceLab() with { EstimatedTotalCostZar = 50m };

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_CostOverLimit_ReturnsCostOverLimit()
    {
        var quest = QuestFixtures.JuiceLab() with { EstimatedTotalCostZar = 50.01m };

        Assert.Equal([QuestErrorCodes.CostOverLimit], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_LimitSetInOptions_UsesTheConfiguredLimit()
    {
        var rule = new MaterialsRule(QuestFixtures.Data, Microsoft.Extensions.Options.Options.Create(new QuestRulesOptions { MaxTotalCostZar = 20m }));

        Assert.Equal([QuestErrorCodes.CostOverLimit], QuestFixtures.Codes(rule.Evaluate(QuestFixtures.JuiceLab())));
    }

    [Fact]
    public void Evaluate_BadItemAndOverLimit_ReturnsBothErrors()
    {
        var quest = QuestFixtures.JuiceLab() with { Materials = [new("drone", 900m)], EstimatedTotalCostZar = 900m };

        Assert.Equal([QuestErrorCodes.MaterialsNotAllowed, QuestErrorCodes.CostOverLimit], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }
}
