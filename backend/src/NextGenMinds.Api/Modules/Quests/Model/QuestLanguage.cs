using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Quests.Model;

/// <summary>Language of the child-facing text.</summary>
public enum QuestLanguage
{
    [JsonStringEnumMemberName("en")]
    English,

    [JsonStringEnumMemberName("xh")]
    IsiXhosa,
}
