using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Missions;

/// <summary>One mission of an assignment as another module sees it. <c>CompletedAt</c> is null while it is not finished.</summary>
public sealed record MissionRecord(
    Guid AssignmentId,
    Guid ChildId,
    string MissionKey,
    Pillar Pillar,
    string MissionTitle,
    string QuestTitle,
    DateTimeOffset? CompletedAt);
