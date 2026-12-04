using System.Text.Json.Nodes;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

public sealed class QuestParserTests
{
    private static JsonObject JuiceLabNode() => (JsonObject)JsonNode.Parse(QuestFixtures.Json("juice-lab.json"))!;

    private static IReadOnlyList<QuestValidationError> ParseFailure(JsonNode node)
    {
        var result = new QuestParser().Parse(node.ToJsonString());
        Assert.True(result.IsFailure);
        return result.Error;
    }

    [Fact]
    public void Parse_JuiceLab_ReturnsQuest()
    {
        var result = new QuestParser().Parse(QuestFixtures.Json("juice-lab.json"));

        Assert.True(result.IsSuccess);
        Assert.Equal(6, result.Value.Missions.Count);
        Assert.Equal(QuestLanguage.English, result.Value.Language);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Parse_NotAQuestObject_ReturnsSchemaInvalid(string json)
    {
        var result = new QuestParser().Parse(json);

        Assert.True(result.IsFailure);
        Assert.Equal([QuestErrorCodes.SchemaInvalid], QuestFixtures.Codes(result.Error));
    }

    [Fact]
    public void Parse_UnknownProperty_ReturnsSchemaInvalidWithPath()
    {
        var node = JuiceLabNode();
        node["bonus"] = "surprise";

        var errors = ParseFailure(node);

        Assert.Equal(QuestErrorCodes.SchemaInvalid, Assert.Single(errors).Code);
    }

    [Fact]
    public void Parse_UnknownPropertyInMission_ReportsMissionPath()
    {
        var node = JuiceLabNode();
        node["missions"]![0]!["extra"] = true;

        var error = Assert.Single(ParseFailure(node));

        Assert.Equal(QuestErrorCodes.SchemaInvalid, error.Code);
        Assert.StartsWith("missions[0]", error.Path, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_MissingRequiredProperty_ReturnsSchemaInvalid()
    {
        var node = JuiceLabNode();
        node.Remove("drivingQuestion");

        Assert.Equal(QuestErrorCodes.SchemaInvalid, Assert.Single(ParseFailure(node)).Code);
    }

    [Fact]
    public void Parse_NullForNonNullableProperty_ReturnsSchemaInvalid()
    {
        var node = JuiceLabNode();
        node["title"] = null;

        Assert.Equal(QuestErrorCodes.SchemaInvalid, Assert.Single(ParseFailure(node)).Code);
    }

    [Fact]
    public void Parse_WrongPillarName_ReturnsSchemaInvalidAtPillarPath()
    {
        var node = JuiceLabNode();
        node["missions"]![0]!["pillar"] = "Cooking";

        var error = Assert.Single(ParseFailure(node));

        Assert.Equal(QuestErrorCodes.SchemaInvalid, error.Code);
        Assert.Equal("missions[0].pillar", error.Path);
    }

    [Fact]
    public void Parse_PillarAsNumber_ReturnsSchemaInvalid()
    {
        var node = JuiceLabNode();
        node["missions"]![0]!["pillar"] = 1;

        Assert.Equal(QuestErrorCodes.SchemaInvalid, Assert.Single(ParseFailure(node)).Code);
    }

    [Fact]
    public void Parse_UnknownLanguage_ReturnsSchemaInvalid()
    {
        var node = JuiceLabNode();
        node["language"] = "fr";

        Assert.Equal(QuestErrorCodes.SchemaInvalid, Assert.Single(ParseFailure(node)).Code);
    }

    [Fact]
    public void Parse_SessionsAsText_ReturnsSchemaInvalid()
    {
        var node = JuiceLabNode();
        node["sessions"] = "six";

        Assert.Equal(QuestErrorCodes.SchemaInvalid, Assert.Single(ParseFailure(node)).Code);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(0)]
    public void Parse_UnsupportedSchemaVersion_ReturnsOnlyUnsupportedVersion(int version)
    {
        var node = JuiceLabNode();
        node["schemaVersion"] = version;

        var error = Assert.Single(ParseFailure(node));

        Assert.Equal(QuestErrorCodes.SchemaUnsupportedVersion, error.Code);
        Assert.Equal("schemaVersion", error.Path);
    }

    [Fact]
    public void Parse_DuplicateProperty_ReturnsSchemaInvalid()
    {
        var json = QuestFixtures.Json("juice-lab.json").Replace("\"sessions\": 6,", "\"sessions\": 6, \"sessions\": 7,", StringComparison.Ordinal);

        var result = new QuestParser().Parse(json);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestErrorCodes.SchemaInvalid, result.Error[0].Code);
    }
}
