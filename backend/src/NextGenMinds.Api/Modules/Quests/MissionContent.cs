using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests;

/// <summary>One mission as the mission player shows it.</summary>
public sealed record MissionContent(
    string Key,
    int Order,
    Pillar Pillar,
    string Title,
    IReadOnlyList<string> Steps,
    string EvidencePrompt,
    int Minutes);
