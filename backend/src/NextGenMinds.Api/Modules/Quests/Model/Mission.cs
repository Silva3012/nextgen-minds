namespace NextGenMinds.Api.Modules.Quests.Model;

public sealed record Mission(
    string Key,
    int Order,
    Pillar Pillar,
    string Title,
    IReadOnlyList<string> Steps,
    string EvidencePrompt,
    IReadOnlyList<string> Skills,
    int Minutes);
