using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Missions.Model;

/// <summary>Where a child is with an assigned Quest. Stored as text, so adding a value needs no migration.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AssignmentStatus>))]
public enum AssignmentStatus
{
    /// <summary>The parent approved it and the child may work on it.</summary>
    Active,

    /// <summary>The child finished every mission.</summary>
    Completed,
}
