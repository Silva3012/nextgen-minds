using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>
/// Generates the JSON Schema for a Quest version from the records. The committed copies live at
/// <c>backend/schemas/quest.v1.schema.json</c> and <c>quest.v2.schema.json</c>; v2 is the contract for the generator's structured output.
/// v1 is kept as it was. v2 differs in two ways: every mission requires <c>coachQuestion</c>, and a mission <c>key</c> has a length limit and a pattern.
/// </summary>
public static class QuestSchemaExporter
{
    private static readonly JsonSerializerOptions _writeOptions = new()
    {
        WriteIndented = true,
        IndentSize = 2,
        NewLine = "\n",
    };

    public static string Generate(int version = QuestParser.CurrentSchemaVersion)
    {
        if (version is < QuestParser.OldestSchemaVersion or > QuestParser.CurrentSchemaVersion)
        {
            throw new ArgumentOutOfRangeException(nameof(version));
        }

        var exporterOptions = new JsonSchemaExporterOptions
        {
            TreatNullObliviousAsNonNullable = true,
            TransformSchemaNode = (context, schema) =>
            {
                if (context.PropertyInfo is { Name: "schemaVersion" } && schema is JsonObject versionNode)
                {
                    versionNode["const"] = version;
                }

                return schema;
            },
        };

        var exported = (JsonObject)JsonSchemaExporter.GetJsonSchemaAsNode(QuestJson.Options, typeof(Quest), exporterOptions);
        AdjustMission(exported, version);

        // Header first, then the exported members, so the file reads top-down.
        var schema = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["title"] = $"Quest v{version}",
        };
        foreach (var (name, value) in exported.ToList())
        {
            exported.Remove(name);
            schema[name] = value;
        }

        return schema.ToJsonString(_writeOptions) + "\n";
    }

    // The record has one Mission type for both versions (coachQuestion is optional in it), so the schema is shaped per version here.
    private static void AdjustMission(JsonObject root, int version)
    {
        var mission = (JsonObject)root["properties"]!["missions"]!["items"]!;
        var properties = (JsonObject)mission["properties"]!;
        properties.Remove("coachQuestion");
        if (version < 2)
        {
            return;
        }

        var key = (JsonObject)properties["key"]!;
        key["maxLength"] = MissionKeyFormat.MaxLength;
        key["pattern"] = MissionKeyFormat.Pattern;
        properties["coachQuestion"] = new JsonObject { ["type"] = "string" };
        ((JsonArray)mission["required"]!).Add("coachQuestion");
    }
}
