using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class LanguageRuleTests
{
    private readonly LanguageRule _rule = new(QuestFixtures.Data, QuestFixtures.DefaultOptions);

    [Fact]
    public void Evaluate_EnglishQuestInEnglish_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Fact]
    public void Evaluate_IsiXhosaQuestInIsiXhosa_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLabXhosa()));

    [Fact]
    public void Evaluate_EnglishTextLabelledIsiXhosa_ReturnsLanguageMismatch()
    {
        var quest = QuestFixtures.JuiceLab() with { Language = QuestLanguage.IsiXhosa };

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.LanguageMismatch, error.Code);
        Assert.Equal("language", error.Path);
    }

    [Fact]
    public void Evaluate_IsiXhosaTextLabelledEnglish_ReturnsLanguageMismatch()
    {
        var quest = QuestFixtures.JuiceLabXhosa() with { Language = QuestLanguage.English };

        Assert.Equal([QuestErrorCodes.LanguageMismatch], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_TextInAnotherLanguage_ReturnsLanguageMismatch()
    {
        var quest = QuestFixtures.JuiceLab();
        quest = quest with
        {
            Title = "Le laboratoire de jus",
            DrivingQuestion = "Comment faire un jus que les gens veulent acheter ?",
            Missions = quest.Missions
                .Select(m => m with { Title = "Une mission", Steps = ["Choisissez trois fruits dans votre cuisine."], EvidencePrompt = "Prenez une photo." })
                .ToList(),
            Show = new("Marche en famille", "Vendre et presenter"),
        };

        Assert.Equal([QuestErrorCodes.LanguageMismatch], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }
}
