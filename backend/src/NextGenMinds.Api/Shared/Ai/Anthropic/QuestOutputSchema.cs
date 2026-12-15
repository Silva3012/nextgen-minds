using System.Text.Json;
using System.Text.Json.Nodes;

namespace NextGenMinds.Api.Shared.Ai.Anthropic;

/// <summary>
/// The committed Quest JSON Schema (<c>backend/schemas/quest.v2.schema.json</c>, copied to the build output),
/// adjusted for the provider: no <c>$schema</c>/<c>title</c> keywords, an explicit <c>type</c> on every enum,
/// no <c>maxLength</c> or <c>pattern</c> (structured output limits string constraints, and a rejected schema costs a paid
/// call; prompt v3 states the key format and <c>MissionKeyRule</c> enforces it), and the language narrowed to the one the
/// request asks for.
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
        RemoveStringConstraints(root);

        if (root["properties"]?["language"] is JsonObject languageProperty)
        {
            languageProperty["enum"] = new JsonArray(JsonValue.Create(language));
        }

        return root;
    }

    private static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "schemas", "quest.v2.schema.json");

    private static void RemoveStringConstraints(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                // Only a string schema loses its constraints. A "properties" map can hold a property that is
                // itself named "pattern" or "maxLength", and that must stay.
                if (obj["type"] is JsonValue type && type.TryGetValue<string>(out var typeName) && typeName == "string")
                {
                    obj.Remove("maxLength");
                    obj.Remove("pattern");
                }

                foreach (var (_, child) in obj.ToList())
                {
                    RemoveStringConstraints(child);
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    RemoveStringConstraints(child);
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
