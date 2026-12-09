using System.Text.Json.Nodes;

namespace D010.ProviderSpike;

/// <summary>
/// The committed Quest JSON Schema, adjusted to the common subset both providers accept in strict mode:
/// no $schema/title keywords, "const" written as a one-value enum, and an explicit "type" on every enum.
/// </summary>
internal static class QuestSchemaForModels
{
    public static JsonObject Load(string path)
    {
        var root = JsonNode.Parse(File.ReadAllText(path))!.AsObject(); // ! safe: the committed schema is an object.
        root.Remove("$schema");
        root.Remove("title");
        Normalise(root);
        return root;
    }

    private static void Normalise(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                if (obj["const"] is JsonNode constant)
                {
                    obj.Remove("const");
                    obj["enum"] = new JsonArray(constant.DeepClone());
                }

                if (obj["enum"] is JsonArray values && obj["type"] is null && values.Count > 0)
                {
                    obj["type"] = values[0]!.GetValueKind() == System.Text.Json.JsonValueKind.Number ? "integer" : "string";
                }

                foreach (var (_, child) in obj.ToList())
                {
                    Normalise(child);
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    Normalise(child);
                }

                break;
        }
    }
}
