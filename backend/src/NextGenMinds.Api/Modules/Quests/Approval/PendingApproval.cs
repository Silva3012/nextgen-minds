namespace NextGenMinds.Api.Modules.Quests.Approval;

/// <summary>One card of <c>GET /approvals</c>: a project a child sent to the parent, with what the parent needs to decide.</summary>
/// <param name="QuestId">The Quest id, used to approve or reject.</param>
/// <param name="ChildId">The child who sent it.</param>
/// <param name="ChildName">The child's first name.</param>
/// <param name="Title">The project's name.</param>
/// <param name="Sessions">How many sessions the project fits in.</param>
/// <param name="MinutesPerSession">Length of one session in minutes.</param>
/// <param name="MissionCount">How many missions there are, the Show mission included.</param>
/// <param name="EstimatedTotalCostZar">Rough cost of the materials in rand.</param>
/// <param name="AdultSteps">What the parent helps with.</param>
/// <param name="SafetyNotes">What to be careful about.</param>
/// <param name="Missions">Every mission in order, the Show mission last.</param>
/// <param name="SentAt">When the child sent it. Newest first in the list.</param>
public sealed record PendingApproval(
    Guid QuestId,
    Guid ChildId,
    string ChildName,
    string Title,
    int Sessions,
    int MinutesPerSession,
    int MissionCount,
    decimal EstimatedTotalCostZar,
    IReadOnlyList<string> AdultSteps,
    IReadOnlyList<string> SafetyNotes,
    IReadOnlyList<ApprovalMissionView> Missions,
    DateTimeOffset SentAt);
