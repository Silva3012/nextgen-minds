using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Missions;

/// <summary>A mission a child finished. <c>Pillar</c> is Show for the final Show mission.</summary>
public sealed record FinishedMission(
    Guid AssignmentId,
    Guid ChildId,
    Guid QuestId,
    string MissionKey,
    Pillar Pillar,
    string MissionTitle,
    string QuestTitle,
    DateTimeOffset CompletedAt);
