using System.Text.Json;
using System.Text.Json.Serialization;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.GenerateQuest;

/// <summary>Writes a Quest as indented JSON for reading in the terminal.</summary>
internal static class QuestPrinter
{
    private static readonly JsonSerializerOptions _options = Create();

    public static string ToJson(Quest quest) => JsonSerializer.Serialize(quest, _options);

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
