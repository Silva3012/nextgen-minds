using System.Text.Json;
using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>
/// The one set of serializer options for Quest JSON. The parser and the schema exporter both use it,
/// so the committed schema and the strictness of parsing cannot drift apart.
/// </summary>
internal static class QuestJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            AllowDuplicateProperties = false,
            NumberHandling = JsonNumberHandling.Strict,
            // A v1 Quest has no coach question: write it back without one instead of with a null.
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
        // Enums as strings only: a number such as 2 must not silently mean a pillar.
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
