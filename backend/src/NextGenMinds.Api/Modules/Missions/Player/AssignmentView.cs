using NextGenMinds.Api.Modules.Missions.Model;

namespace NextGenMinds.Api.Modules.Missions.Player;

/// <summary>An assignment as the mission player and the Home card show it.</summary>
public sealed record AssignmentView(
    Guid AssignmentId,
    Guid QuestId,
    string Title,
    IReadOnlyList<string> Interests,
    AssignmentStatus Status,
    IReadOnlyList<AssignmentMissionView> Missions);
