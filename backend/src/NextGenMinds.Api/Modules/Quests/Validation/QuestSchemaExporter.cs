using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>
/// Generates the JSON Schema for Quest v1 from the records. The committed copy lives at
/// <c>backend/schemas/quest.v1.schema.json</c> and is the contract for the generator's structured output.
/// </summary>
public static class QuestSchemaExporter
{
    private static readonly JsonSerializerOptions _writeOptions = new()
    {
        WriteIndented = true,
        IndentSize = 2,
        NewLine = "\n",
    };

    public static string Generate()
    {
        var exporterOptions = new JsonSchemaExporterOptions
        {
            TreatNullObliviousAsNonNullable = true,
            TransformSchemaNode = (context, schema) =>
            {
                if (context.PropertyInfo is { Name: "schemaVersion" } && schema is JsonObject version)
                {
                    version["const"] = QuestParser.SupportedSchemaVersion;
                }

                return schema;
            },
        };

        var exported = (JsonObject)JsonSchemaExporter.GetJsonSchemaAsNode(QuestJson.Options, typeof(Quest), exporterOptions);

        // Header first, then the exported members, so the file reads top-down.
        var schema = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["title"] = "Quest v1",
        };
        foreach (var (name, value) in exported.ToList())
        {
            exported.Remove(name);
            schema[name] = value;
        }

        return schema.ToJsonString(_writeOptions) + "\n";
    }
}
