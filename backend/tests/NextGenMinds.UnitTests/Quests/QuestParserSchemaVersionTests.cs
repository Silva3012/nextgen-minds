using System.Text.Json.Nodes;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

/// <summary>The parser reads schema v1 and v2, and holds each to its own shape.</summary>
public sealed class QuestParserSchemaVersionTests
{
    private static JsonObject Node(string file) => (JsonObject)JsonNode.Parse(QuestFixtures.Json(file))!;

    [Fact]
    public void Parse_V1Quest_ReadsItWithNoCoachQuestions()
    {
        var result = new QuestParser().Parse(QuestFixtures.Json("juice-lab.json"));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.SchemaVersion);
        Assert.All(result.Value.Missions, m => Assert.Null(m.CoachQuestion));
    }

    [Fact]
    public void Parse_V2Quest_ReadsEveryCoachQuestion()
    {
        var result = new QuestParser().Parse(QuestFixtures.Json("juice-lab-v2.json"));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.SchemaVersion);
        Assert.All(result.Value.Missions, m => Assert.False(string.IsNullOrWhiteSpace(m.CoachQuestion)));
    }

    [Fact]
    public void Parse_V2MissionWithoutCoachQuestion_ReturnsSchemaInvalidAtThatMission()
    {
        var node = Node("juice-lab-v2.json");
        node["missions"]![2]!.AsObject().Remove("coachQuestion");

        var error = Assert.Single(new QuestParser().Parse(node.ToJsonString()).Error);

        Assert.Equal(QuestErrorCodes.SchemaInvalid, error.Code);
        Assert.Equal("missions[2].coachQuestion", error.Path);
    }

    [Fact]
    public void Parse_V2MissionWithNullCoachQuestion_ReturnsSchemaInvalid()
    {
        var node = Node("juice-lab-v2.json");
        node["missions"]![0]!["coachQuestion"] = null;

        Assert.Equal(QuestErrorCodes.SchemaInvalid, Assert.Single(new QuestParser().Parse(node.ToJsonString()).Error).Code);
    }

    [Fact]
    public void Parse_V1QuestWithACoachQuestion_ReturnsSchemaInvalid()
    {
        var node = Node("juice-lab.json");
        node["missions"]![0]!["coachQuestion"] = "Why?";

        var error = Assert.Single(new QuestParser().Parse(node.ToJsonString()).Error);

        Assert.Equal(QuestErrorCodes.SchemaInvalid, error.Code);
        Assert.Equal("missions[0].coachQuestion", error.Path);
    }

    [Fact]
    public void Parse_V2Quest_RoundTripsThroughTheStorageSerializer()
    {
        var quest = QuestFixtures.JuiceLabV2();

        var json = System.Text.Json.JsonSerializer.Serialize(quest, QuestJson.Options);
        var again = new QuestParser().Parse(json);

        Assert.True(again.IsSuccess);
        Assert.Equal(quest.Missions.Select(m => m.CoachQuestion), again.Value.Missions.Select(m => m.CoachQuestion));
    }

    [Fact]
    public void Parse_V1Quest_IsWrittenBackWithoutACoachQuestionProperty()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(QuestFixtures.JuiceLab(), QuestJson.Options);

        Assert.DoesNotContain("coachQuestion", json, StringComparison.Ordinal);
    }
}
