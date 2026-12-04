using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class FoodAllergyRuleTests
{
    private readonly FoodAllergyRule _rule = new(QuestFixtures.Data);

    [Fact]
    public void Evaluate_FoodQuestWithAllergyNote_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Fact]
    public void Evaluate_FoodQuestWithoutAllergyNote_ReturnsMissingAllergyNote()
    {
        var quest = QuestFixtures.JuiceLab() with { SafetyNotes = ["Wash your hands first."] };

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.FoodMissingAllergyNote, error.Code);
        Assert.Equal("safetyNotes", error.Path);
    }

    [Fact]
    public void Evaluate_FoodOnlyInInterests_ReturnsMissingAllergyNote()
    {
        var quest = NonFoodQuest() with { Interests = ["food"] };

        Assert.Equal([QuestErrorCodes.FoodMissingAllergyNote], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_FoodOnlyInMaterials_ReturnsMissingAllergyNote()
    {
        var quest = NonFoodQuest() with { Materials = [new("lemons", 10m)] };

        Assert.Equal([QuestErrorCodes.FoodMissingAllergyNote], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Theory]
    [InlineData("Check for allergies first.")]
    [InlineData("Someone may be ALLERGIC to nuts.")]
    public void Evaluate_AllergyNoteWordedDifferently_Passes(string note)
    {
        var quest = QuestFixtures.JuiceLab() with { SafetyNotes = ["Wash hands.", note] };

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_NoFoodAnywhere_NeedsNoAllergyNote()
    {
        Assert.Empty(_rule.Evaluate(NonFoodQuest()));
    }

    // Juice Lab with the food taken out, to prove the rule only fires for food.
    private static Api.Modules.Quests.Model.Quest NonFoodQuest()
    {
        var quest = QuestFixtures.JuiceLab();
        return quest with
        {
            Title = "Box Town",
            DrivingQuestion = "How can you build a tiny town?",
            Interests = ["music"],
            Materials = [new("cardboard box", 0m)],
            AdultSteps = [],
            SafetyNotes = [],
            Missions = quest.Missions
                .Select(m => m with { Title = "Build part " + m.Key, Steps = ["Build a small part of the town."], EvidencePrompt = "Take a photo of it." })
                .ToList(),
            Show = new("Family", "Walk around the town"),
        };
    }
}
