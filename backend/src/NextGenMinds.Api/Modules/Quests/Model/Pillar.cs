using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Quests.Model;

/// <summary>The four pillars plus the final Show mission (domain rule 1 and 2).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Pillar>))]
public enum Pillar
{
    Create,
    Discover,
    Engineer,
    Build,
    Show,
}
