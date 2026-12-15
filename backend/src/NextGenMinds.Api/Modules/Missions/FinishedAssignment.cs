namespace NextGenMinds.Api.Modules.Missions;

/// <summary>A project with every mission finished. <c>MissionKeys</c> are all of the Quest's missions.</summary>
public sealed record FinishedAssignment(
    Guid AssignmentId,
    Guid ChildId,
    string QuestTitle,
    IReadOnlyList<string> MissionKeys,
    DateTimeOffset CompletedAt);
