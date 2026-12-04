using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

public sealed class QuestSchemaDriftTests
{
    private const string UpdateVariable = "UPDATE_QUEST_SCHEMA";

    [Fact]
    public void Generate_Always_MatchesCommittedSchemaFile()
    {
        var generated = QuestSchemaExporter.Generate();
        var committedPath = FindCommittedSchemaPath();

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(committedPath, generated);
            return;
        }

        var committed = File.ReadAllText(committedPath).ReplaceLineEndings("\n");
        Assert.True(
            committed == generated,
            "backend/schemas/quest.v1.schema.json is out of date with the Quest records. "
            + $"Regenerate it with: {UpdateVariable}=1 dotnet test backend --filter Generate_Always_MatchesCommittedSchemaFile "
            + "and commit the changed file. If the change is a breaking one, bump the schema version instead.");
    }

    [Fact]
    public void Generate_Always_RequiresSchemaVersionOneAndRejectsExtraProperties()
    {
        var schema = QuestSchemaExporter.Generate();

        Assert.Contains("\"const\": 1", schema, StringComparison.Ordinal);
        Assert.Contains("\"additionalProperties\": false", schema, StringComparison.Ordinal);
    }

    // The test output copy is a build artifact; the update has to write the file in the repository.
    private static string FindCommittedSchemaPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "schemas", "quest.v1.schema.json");
            if (File.Exists(candidate) && Directory.Exists(Path.Combine(directory.FullName, "src")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not find backend/schemas/quest.v1.schema.json above " + AppContext.BaseDirectory);
    }
}
