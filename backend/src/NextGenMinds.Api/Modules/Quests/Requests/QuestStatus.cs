using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Where a stored Quest is on its way to a child. Stored as text, so adding a value needs no migration.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<QuestStatus>))]
public enum QuestStatus
{
    /// <summary>Generated and checked; the child is reading it and has not sent it on.</summary>
    Draft,

    /// <summary>The child sent it to a parent, who has not answered yet.</summary>
    AwaitingApproval,

    /// <summary>The child asked for a new idea instead. Kept for the record; never shown again.</summary>
    Replaced,

    /// <summary>A parent said yes. The child has an assignment for it.</summary>
    Approved,

    /// <summary>A parent asked for a new idea instead. Kept for the record.</summary>
    Rejected,
}
