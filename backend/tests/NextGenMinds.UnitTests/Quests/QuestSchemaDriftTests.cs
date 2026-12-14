using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

public sealed class QuestSchemaDriftTests
{
    private const string UpdateVariable = "UPDATE_QUEST_SCHEMA";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Generate_Always_MatchesCommittedSchemaFile(int version)
    {
        var generated = QuestSchemaExporter.Generate(version);
        var committedPath = FindCommittedSchemaPath(version);

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(committedPath, generated);
            return;
        }

        var committed = File.ReadAllText(committedPath).ReplaceLineEndings("\n");
        Assert.True(
            committed == generated,
            $"backend/schemas/quest.v{version}.schema.json is out of date with the Quest records. "
            + $"Regenerate it with: {UpdateVariable}=1 dotnet test backend --filter Generate_Always_MatchesCommittedSchemaFile "
            + "and commit the changed file. If the change is a breaking one, bump the schema version instead.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Generate_Always_PinsItsSchemaVersionAndRejectsExtraProperties(int version)
    {
        var schema = QuestSchemaExporter.Generate(version);

        Assert.Contains($"\"const\": {version}", schema, StringComparison.Ordinal);
        Assert.Contains("\"additionalProperties\": false", schema, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_V1_HasNoCoachQuestionAndNoKeyLimit()
    {
        var schema = QuestSchemaExporter.Generate(1);

        Assert.DoesNotContain("coachQuestion", schema, StringComparison.Ordinal);
        Assert.DoesNotContain("maxLength", schema, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_V2_RequiresCoachQuestionOnEveryMissionAndLimitsTheKey()
    {
        var mission = System.Text.Json.Nodes.JsonNode.Parse(QuestSchemaExporter.Generate(2))!["properties"]!["missions"]!["items"]!;

        Assert.Contains("coachQuestion", mission["required"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Equal("string", mission["properties"]!["coachQuestion"]!["type"]!.GetValue<string>());
        Assert.Equal(MissionKeyFormat.MaxLength, mission["properties"]!["key"]!["maxLength"]!.GetValue<int>());
        Assert.Equal(MissionKeyFormat.Pattern, mission["properties"]!["key"]!["pattern"]!.GetValue<string>());
    }

    // The test output copy is a build artifact; the update has to write the file in the repository.
    private static string FindCommittedSchemaPath(int version)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "schemas", $"quest.v{version}.schema.json");
            if (File.Exists(candidate) && Directory.Exists(Path.Combine(directory.FullName, "src")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find backend/schemas/quest.v{version}.schema.json above " + AppContext.BaseDirectory);
    }
}
