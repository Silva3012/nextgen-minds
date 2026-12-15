using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>
/// One project card. <c>PillarsWithEvidence</c> lists, in pillar order (Show last), the pillars that have a Ready photo or voice
/// note on any of the project's missions. <c>Cover</c> is the latest Ready photo, or null when there is none.
/// </summary>
public sealed record PortfolioProjectView(
    Guid AssignmentId,
    string QuestTitle,
    ProjectStatus Status,
    int MissionsDone,
    int MissionsTotal,
    IReadOnlyList<Pillar> PillarsWithEvidence,
    bool HasStamp,
    ProjectCover? Cover,
    DateTimeOffset LastActivityAt);
