using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

/// <summary>Shared test setup: fixture files, default rule options and a real validator wired like production.</summary>
internal static class QuestFixtures
{
    public static readonly QuestRuleData Data = QuestRuleData.LoadEmbedded();

    public static IOptions<QuestRulesOptions> DefaultOptions { get; } = Options.Create(new QuestRulesOptions());

    public static string Json(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Quests", "Fixtures", fileName));

    public static Quest JuiceLab() => Parse(Json("juice-lab.json"));

    /// <summary>The Juice Lab Quest in schema v2: a coach question on every mission.</summary>
    public static Quest JuiceLabV2() => Parse(Json("juice-lab-v2.json"));

    public static Quest JuiceLabXhosa() => Parse(Json("juice-lab-xh.json"));

    public static Quest Parse(string json)
    {
        var result = new QuestParser().Parse(json);
        Assert.True(result.IsSuccess, "Fixture should parse: " + (result.IsFailure ? result.Error[0].Message : string.Empty));
        return result.Value;
    }

    public static QuestValidator Validator() => new(new QuestParser(), AllRules());

    public static IReadOnlyList<IQuestRule> AllRules() =>
    [
        new SchemaStructureRule(),
        new PillarCoverageRule(),
        new MaterialsRule(Data, DefaultOptions),
        new BlockedActivitiesRule(Data),
        new FoodAllergyRule(Data),
        new TimeRule(),
        new ReadingLevelRule(DefaultOptions),
        new LanguageRule(Data, DefaultOptions),
        new MissionKeyRule(),
        new CoachQuestionShapeRule(),
        new CoachQuestionLengthRule(DefaultOptions),
        new CoachQuestionOpenRule(Data),
        new CoachQuestionPersonalDetailsRule(Data),
    ];

    public static IReadOnlyList<string> Codes(IReadOnlyList<QuestValidationError> errors) =>
        errors.Select(e => e.Code).ToList();

    /// <summary>Replaces one mission, keeping the rest.</summary>
    public static Quest WithMission(this Quest quest, int index, Func<Mission, Mission> change) =>
        quest with { Missions = quest.Missions.Select((m, i) => i == index ? change(m) : m).ToList() };
}
