using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.CheckWork;

/// <summary>A finished mission waiting for a parent to look at its evidence. Links in <c>Evidence</c> read for five minutes.</summary>
public sealed record CheckWorkItem(
    Guid ChildId,
    string ChildName,
    string Avatar,
    Guid AssignmentId,
    string MissionKey,
    string QuestTitle,
    string MissionTitle,
    Pillar Pillar,
    DateTimeOffset CompletedAt,
    string? Reflection,
    IReadOnlyList<EvidenceView> Evidence);
