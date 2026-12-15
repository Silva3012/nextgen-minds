namespace NextGenMinds.Api.Modules.Quests.Model;

/// <param name="CoachQuestion">
/// The one "why do you think...?" question for this mission (schema v2). Null only for a schema v1 Quest,
/// which has none: the parser makes it required for v2 and rejects it in v1.
/// </param>
public sealed record Mission(
    string Key,
    int Order,
    Pillar Pillar,
    string Title,
    IReadOnlyList<string> Steps,
    string EvidencePrompt,
    IReadOnlyList<string> Skills,
    int Minutes,
    string? CoachQuestion = null);
