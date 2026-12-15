namespace NextGenMinds.Api.Modules.Missions;

/// <summary>
/// One assignment (an approved Quest handed to the child) with every mission of the Quest in order. <c>LastActivityAt</c> is
/// the latest of: the assignment being handed over, a mission being finished, the project being finished.
/// </summary>
public sealed record ChildProject(
    Guid AssignmentId,
    Guid ChildId,
    string QuestTitle,
    bool IsFinished,
    DateTimeOffset StartedAt,
    DateTimeOffset LastActivityAt,
    IReadOnlyList<ProjectMission> Missions);
