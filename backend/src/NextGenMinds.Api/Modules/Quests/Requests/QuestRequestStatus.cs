using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Where a child's request is. Sent to the client by name.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<QuestRequestStatus>))]
public enum QuestRequestStatus
{
    /// <summary>Saved and waiting for the worker.</summary>
    Queued,

    /// <summary>The worker is making the Quest.</summary>
    Generating,

    /// <summary>A Quest was made and stored.</summary>
    Ready,

    /// <summary>No Quest came out. <see cref="QuestRequestRecord.FailureCode"/> says why.</summary>
    Failed,
}
