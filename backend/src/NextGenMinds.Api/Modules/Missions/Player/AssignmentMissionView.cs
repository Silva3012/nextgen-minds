using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Missions.Player;

/// <summary>One mission in the player, with the child's state for it.</summary>
public sealed record AssignmentMissionView(
    string Key,
    int Order,
    Pillar Pillar,
    string Title,
    IReadOnlyList<string> Steps,
    string EvidencePrompt,
    int Minutes,
    string CoachQuestion,
    MissionState State);
