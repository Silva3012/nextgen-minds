using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectStatus>))]
public enum ProjectStatus
{
    /// <summary>Some missions are not finished yet.</summary>
    InProgress,

    /// <summary>Every mission is finished.</summary>
    Finished,
}
