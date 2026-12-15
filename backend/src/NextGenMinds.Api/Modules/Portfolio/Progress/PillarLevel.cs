using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>A child's level in one pillar (D-029).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PillarLevel>))]
public enum PillarLevel
{
    Spark,
    Practise,
    Strong,
    Expert,
}
