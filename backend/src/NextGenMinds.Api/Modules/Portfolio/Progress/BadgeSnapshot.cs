using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>Everything the badge rules read, built once per request. Rules are pure functions of it.</summary>
/// <param name="FinishedMissions">Missions the child finished (any pillar, Show included).</param>
/// <param name="FinishedAssignments">Projects with every mission finished.</param>
/// <param name="EvidenceReady">Assignment and mission key of every mission that has a Ready photo or voice note.</param>
/// <param name="Confirmations">Missions a parent confirmed.</param>
public sealed record BadgeSnapshot(
    IReadOnlyList<FinishedMission> FinishedMissions,
    IReadOnlyList<FinishedAssignment> FinishedAssignments,
    IReadOnlySet<(Guid AssignmentId, string MissionKey)> EvidenceReady,
    IReadOnlyList<MissionConfirmation> Confirmations);
