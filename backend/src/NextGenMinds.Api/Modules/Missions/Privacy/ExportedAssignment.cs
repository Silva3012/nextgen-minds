using NextGenMinds.Api.Modules.Missions.Model;

namespace NextGenMinds.Api.Modules.Missions.Privacy;

/// <summary>An assignment as <c>family.json</c> lists it, with the missions the child finished.</summary>
public sealed record ExportedAssignment(
    Guid Id,
    Guid QuestId,
    AssignmentStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<ExportedMissionProgress> FinishedMissions);

public sealed record ExportedMissionProgress(string MissionKey, DateTimeOffset CompletedAt);
