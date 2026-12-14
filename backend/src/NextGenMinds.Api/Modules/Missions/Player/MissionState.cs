using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Missions.Player;

/// <summary>Where one mission is for the child. Not stored: worked out from the finished keys.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MissionState>))]
public enum MissionState
{
    Done,

    /// <summary>The one mission the child can finish next.</summary>
    Now,

    Next,
}
