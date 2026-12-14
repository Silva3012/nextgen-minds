using System.Text.Json;
using System.Text.Json.Nodes;

namespace NextGenMinds.Api.Shared.Ai.Anthropic;

/// <summary>
/// The committed Quest JSON Schema (<c>backend/schemas/quest.v2.schema.json</c>, copied to the build output),
/// adjusted for the provider: no <c>$schema</c>/<c>title</c> keywords, an explicit <c>type</c> on every enum,
/// no <c>maxLength</c> (structured output does not accept string length limits; the key <c>pattern</c> keeps the same limit
/// and the validator checks both), and the language narrowed to the one the request asks for.
/// </summary>
internal static class QuestOutputSchema
{
    public static JsonObject Create(string language) => Create(File.ReadAllText(DefaultPath), language);

    public static JsonObject Create(string schemaJson, string language)
    {
        var root = JsonNode.Parse(schemaJson)?.AsObject()
            ?? throw new InvalidOperationException("The Quest schema is not a JSON object.");
        root.Remove("$schema");
        root.Remove("title");
        AddEnumTypes(root);
        RemoveMaxLength(root);

        if (root["properties"]?["language"] is JsonObject languageProperty)
        {
            languageProperty["enum"] = new JsonArray(JsonValue.Create(language));
        }

        return root;
    }

    private static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "schemas", "quest.v2.schema.json");

    private static void RemoveMaxLength(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                obj.Remove("maxLength");
                foreach (var (_, child) in obj.ToList())
                {
                    RemoveMaxLength(child);
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    RemoveMaxLength(child);
                }

                break;
        }
    }

    private static void AddEnumTypes(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                if (obj["enum"] is JsonArray { Count: > 0 } values && obj["type"] is null)
                {
                    obj["type"] = values[0]?.GetValueKind() == JsonValueKind.Number ? "integer" : "string";
                }

                foreach (var (_, child) in obj.ToList())
                {
                    AddEnumTypes(child);
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    AddEnumTypes(child);
                }

                break;
        }
    }
}
