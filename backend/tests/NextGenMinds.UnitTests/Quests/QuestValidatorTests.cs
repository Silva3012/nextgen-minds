using System.Text.Json.Nodes;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

public sealed class QuestValidatorTests
{
    private static JsonObject JuiceLabNode() => (JsonObject)JsonNode.Parse(QuestFixtures.Json("juice-lab.json"))!;

    [Fact]
    public void Validate_SeveralRulesBroken_ReturnsEveryErrorFromEveryRule()
    {
        var node = JuiceLabNode();
        node["estimatedTotalCostZar"] = 500;
        node["safetyNotes"] = new JsonArray();
        node["missions"]![5]!["pillar"] = "Build";
        node["missions"]![0]!["minutes"] = 90;

        var result = QuestFixtures.Validator().Validate(node.ToJsonString());

        Assert.True(result.IsFailure);
        var codes = QuestFixtures.Codes(result.Error);
        Assert.Contains(QuestErrorCodes.CostOverLimit, codes);
        Assert.Contains(QuestErrorCodes.FoodMissingAllergyNote, codes);
        Assert.Contains(QuestErrorCodes.ShowNotExactlyOne, codes);
        Assert.Contains(QuestErrorCodes.TimeMissionTooLong, codes);
    }

    [Fact]
    public void Validate_SchemaBroken_ReturnsOnlySchemaErrors()
    {
        var node = JuiceLabNode();
        node["estimatedTotalCostZar"] = 500; // would also break the cost rule
        node.Remove("title");

        var result = QuestFixtures.Validator().Validate(node.ToJsonString());

        Assert.Equal([QuestErrorCodes.SchemaInvalid], QuestFixtures.Codes(result.Error));
    }

    [Fact]
    public void Validate_UnsupportedVersion_ReturnsOnlyUnsupportedVersion()
    {
        var node = JuiceLabNode();
        node["schemaVersion"] = 2;

        var result = QuestFixtures.Validator().Validate(node.ToJsonString());

        Assert.Equal([QuestErrorCodes.SchemaUnsupportedVersion], QuestFixtures.Codes(result.Error));
    }

    [Fact]
    public void Validate_ExtraRuleRegistered_IsRunWithoutChangingTheValidator()
    {
        var validator = new QuestValidator(new QuestParser(), [.. QuestFixtures.AllRules(), new AlwaysFailsRule()]);

        var result = validator.Validate(QuestFixtures.Json("juice-lab.json"));

        Assert.Equal(["test.alwaysFails"], QuestFixtures.Codes(result.Error));
    }

    private sealed class AlwaysFailsRule : IQuestRule
    {
        public IReadOnlyList<QuestValidationError> Evaluate(Quest quest) => [new("test.alwaysFails", "Always fails.", string.Empty)];
    }
}
