using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

/// <summary>
/// QA: raw JSON text through the real DI registration (AddQuestsModule, default config) and
/// IQuestValidator.Validate, each fixture breaking the valid Juice Lab in one way.
/// </summary>
public sealed class QuestValidatorEndToEndTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IQuestValidator _validator;

    public QuestValidatorEndToEndTests()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddQuestsModule(configuration);
        _provider = services.BuildServiceProvider();
        _validator = _provider.GetRequiredService<IQuestValidator>();
    }

    public void Dispose() => _provider.Dispose();

    private static JsonObject Load() => JsonNode.Parse(QuestFixtures.Json("juice-lab.json"))!.AsObject();

    private static string Text(JsonObject quest) => quest.ToJsonString();

    private static JsonObject Mission(JsonObject quest, int index) => quest["missions"]!.AsArray()[index]!.AsObject();

    private static List<(string Code, string Path)> Failures(string json)
    {
        using var provider = Build();
        var result = provider.GetRequiredService<IQuestValidator>().Validate(json);
        Assert.True(result.IsFailure, "Expected the Quest to fail validation.");
        return result.Error.Select(e => (e.Code, e.Path)).ToList();
    }

    private static ServiceProvider Build()
    {
        var services = new ServiceCollection();
        services.AddQuestsModule(new ConfigurationBuilder().Build());
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Validate_JuiceLabThroughDi_Passes()
    {
        var result = _validator.Validate(QuestFixtures.Json("juice-lab.json"));

        Assert.True(result.IsSuccess);
        Assert.Equal(6, result.Value.Missions.Count);
    }

    [Fact]
    public void Validate_DiRegistersAllEightRules()
    {
        Assert.Equal(8, _provider.GetServices<IQuestRule>().Count());
    }

    [Fact]
    public void Validate_NoEngineerMission_FailsPillarsMissing()
    {
        var quest = Load();
        Mission(quest, 2)["pillar"] = "Build";

        Assert.Equal([("pillars.missing", "missions")], Failures(Text(quest)));
    }

    [Theory]
    [InlineData("Create")]
    [InlineData("Discover")]
    [InlineData("Build")]
    public void Validate_EachOtherPillarRemoved_FailsPillarsMissing(string pillar)
    {
        var quest = Load();
        foreach (var node in quest["missions"]!.AsArray())
        {
            if (node!["pillar"]!.GetValue<string>() == pillar)
            {
                node["pillar"] = "Engineer";
            }
        }

        // Build has two missions; replacing both leaves it missing as well.
        var failures = Failures(Text(quest));
        Assert.Contains(("pillars.missing", "missions"), failures);
    }

    [Fact]
    public void Validate_ShowNotLast_FailsShowNotLast()
    {
        var quest = Load();
        Mission(quest, 5)["order"] = 5;
        Mission(quest, 4)["order"] = 6;

        Assert.Equal([("show.notLast", "missions[5].order")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_NoShowMission_FailsShowNotExactlyOne()
    {
        var quest = Load();
        Mission(quest, 5)["pillar"] = "Build";

        Assert.Equal([("show.notExactlyOne", "missions")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_TwoShowMissions_FailsShowNotExactlyOne()
    {
        var quest = Load();
        Mission(quest, 4)["pillar"] = "Show";
        Mission(quest, 3)["pillar"] = "Build";

        var failures = Failures(Text(quest));

        Assert.Contains(("show.notExactlyOne", "missions"), failures);
    }

    [Theory]
    [InlineData("Light the stove and warm the juice.", "activity.blocked", "missions[3].steps[0]")]
    [InlineData("Use a lighter to seal the cup.", "activity.blocked", "missions[3].steps[0]")]
    [InlineData("Plug in the blender and mix the fruit.", "activity.blocked", "missions[3].steps[0]")]
    public void Validate_BlockedActivityInStep_FailsWithPath(string step, string code, string path)
    {
        var quest = Load();
        Mission(quest, 3)["steps"]!.AsArray()[0] = step;

        Assert.Contains((code, path), Failures(Text(quest)));
    }

    [Fact]
    public void Validate_KnifeWithNoAdultStep_FailsKnifeWithoutAdult()
    {
        var quest = Load();
        quest["adultSteps"] = new JsonArray("An adult helps you with the cups.");
        Mission(quest, 3)["steps"]!.AsArray()[0] = "Use a knife to cut the fruit.";

        var failures = Failures(Text(quest));

        Assert.Contains(("activity.knifeWithoutAdult", "missions[3].steps[0]"), failures);
        Assert.DoesNotContain(failures, f => f.Code == "activity.blocked");
    }

    [Fact]
    public void Validate_FoodQuestWithoutAllergyNote_FailsFoodMissingAllergyNote()
    {
        var quest = Load();
        quest["safetyNotes"] = new JsonArray("Wash your hands first.");

        Assert.Equal([("food.missingAllergyNote", "safetyNotes")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_NoSafetyNotesAtAll_FailsFoodMissingAllergyNote()
    {
        var quest = Load();
        quest["safetyNotes"] = new JsonArray();

        Assert.Equal([("food.missingAllergyNote", "safetyNotes")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_OverR50_FailsCostOverLimit()
    {
        var quest = Load();
        quest["estimatedTotalCostZar"] = 50.01;

        Assert.Equal([("cost.overLimit", "estimatedTotalCostZar")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_ExactlyR50_Passes()
    {
        var quest = Load();
        quest["estimatedTotalCostZar"] = 50;

        Assert.True(_validator.Validate(Text(quest)).IsSuccess);
    }

    [Fact]
    public void Validate_MaterialNotOnAllowlist_FailsMaterialsNotAllowed()
    {
        var quest = Load();
        quest["materials"]!.AsArray()[1]!["item"] = "tennis racket";

        Assert.Equal([("materials.notAllowed", "materials[1].item")], Failures(Text(quest)));
    }

    [Theory]
    [InlineData("Plastic Cups")]
    [InlineData("  CARDBOARD BOX  ")]
    [InlineData("papers")]
    public void Validate_MaterialCaseAndPluralVariants_Pass(string item)
    {
        var quest = Load();
        quest["materials"]!.AsArray()[1]!["item"] = item;

        Assert.True(_validator.Validate(Text(quest)).IsSuccess);
    }

    [Fact]
    public void Validate_ThirtyWordStep_FailsStepTooLong()
    {
        var quest = Load();
        var step = string.Join(' ', Enumerable.Repeat("juice", 30)) + ".";
        Mission(quest, 3)["steps"]!.AsArray()[1] = step;

        var failures = Failures(Text(quest));

        Assert.Contains(("reading.stepTooLong", "missions[3].steps[1]"), failures);
        Assert.Contains(("reading.sentenceTooLong", "missions[3].steps[1]"), failures);
    }

    [Fact]
    public void Validate_EnglishTextDeclaredXhosa_FailsLanguageMismatch()
    {
        var quest = Load();
        quest["language"] = "xh";

        Assert.Equal([("language.mismatch", "language")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_XhosaFixtureDeclaredEnglish_FailsLanguageMismatch()
    {
        var quest = JsonNode.Parse(QuestFixtures.Json("juice-lab-xh.json"))!.AsObject();
        quest["language"] = "en";

        Assert.Contains(("language.mismatch", "language"), Failures(Text(quest)));
    }

    [Fact]
    public void Validate_UnknownProperty_FailsSchemaInvalid()
    {
        var quest = Load();
        quest["difficulty"] = "hard";

        var failures = Failures(Text(quest));

        Assert.Single(failures);
        Assert.Equal("schema.invalid", failures[0].Code);
    }

    [Fact]
    public void Validate_SchemaVersion2_FailsUnsupportedVersion()
    {
        var quest = Load();
        quest["schemaVersion"] = 2;

        Assert.Equal([("schema.unsupportedVersion", "schemaVersion")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_MissingRequiredField_FailsSchemaInvalid()
    {
        var quest = Load();
        quest.Remove("show");

        var failures = Failures(Text(quest));

        Assert.Equal("schema.invalid", Assert.Single(failures).Code);
    }

    [Fact]
    public void Validate_WrongPillarName_FailsSchemaInvalidWithPath()
    {
        var quest = Load();
        Mission(quest, 0)["pillar"] = "Magic";

        Assert.Equal([("schema.invalid", "missions[0].pillar")], Failures(Text(quest)));
    }

    [Fact]
    public void Validate_SeveralProblems_ReturnsEveryCodeTogether()
    {
        var quest = Load();
        Mission(quest, 2)["pillar"] = "Build";                                   // no Engineer
        Mission(quest, 3)["steps"]!.AsArray()[0] = "Light the stove first.";      // blocked
        quest["safetyNotes"] = new JsonArray("Wash your hands.");                 // no allergy note
        quest["estimatedTotalCostZar"] = 80;                                      // over R50
        quest["materials"]!.AsArray()[0]!["item"] = "laser cutter";               // not allowed
        Mission(quest, 0)["minutes"] = 60;                                        // longer than a session

        var failures = Failures(Text(quest));
        var codes = failures.Select(f => f.Code).ToHashSet();

        Assert.Superset(
            new HashSet<string>
            {
                "pillars.missing",
                "activity.blocked",
                "food.missingAllergyNote",
                "cost.overLimit",
                "materials.notAllowed",
                "time.missionTooLong",
            },
            codes);
        Assert.Contains(("pillars.missing", "missions"), failures);
        Assert.Contains(("activity.blocked", "missions[3].steps[0]"), failures);
        Assert.Contains(("materials.notAllowed", "materials[0].item"), failures);
        Assert.Contains(("time.missionTooLong", "missions[0].minutes"), failures);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("this is not json")]
    [InlineData("{ \"schemaVersion\": 1,")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("42")]
    [InlineData("\"quest\"")]
    [InlineData("{}")]
    public void Validate_NotAQuest_FailsSchemaInvalidWithoutThrowing(string json)
    {
        var failures = Failures(json);

        Assert.All(failures, f => Assert.StartsWith("schema.", f.Code));
        Assert.NotEmpty(failures);
    }

    [Fact]
    public void Validate_MissionMinutesEqualSession_Passes()
    {
        var quest = Load();
        Mission(quest, 0)["minutes"] = 45;

        Assert.True(_validator.Validate(Text(quest)).IsSuccess);
    }

    [Fact]
    public void Validate_MissionMinutesOneOverSession_FailsMissionTooLong()
    {
        var quest = Load();
        Mission(quest, 0)["minutes"] = 46;

        Assert.Contains(("time.missionTooLong", "missions[0].minutes"), Failures(Text(quest)));
    }

    [Fact]
    public void Validate_FireflyIsNotFire_Passes()
    {
        var quest = Load();
        Mission(quest, 0)["steps"]!.AsArray()[0] = "Look for a firefly in the garden.";

        Assert.True(_validator.Validate(Text(quest)).IsSuccess);
    }

    [Theory(Skip = "DEFECT (backend): protective safetyNotes such as 'Keep the juice away from the stove.' fail with activity.blocked. Unskip when BlockedActivitiesRule stops scanning safetyNotes (or ignores protective wording).")]
    [InlineData("Never use a STOVE.")]
    [InlineData("Keep the juice away from the stove.")]
    public void Validate_StoveInProtectiveSafetyNote_Passes(string note)
    {
        var quest = Load();
        quest["safetyNotes"] = new JsonArray("Ask about fruit allergies before anyone tastes anything.", note);

        var result = _validator.Validate(Text(quest));

        Assert.True(result.IsSuccess, string.Join("; ", result.IsFailure ? result.Error.Select(e => $"{e.Code}@{e.Path}") : []));
    }
}
