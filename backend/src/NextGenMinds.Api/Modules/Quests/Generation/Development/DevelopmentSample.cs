using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Generation.Development;

/// <summary>One hand-written sample Quest the development provider can return, plus the interest words that suit it.</summary>
internal sealed record DevelopmentSample(
    string Title,
    string DrivingQuestion,
    IReadOnlyList<string> Keywords,
    IReadOnlyList<Material> Materials,
    decimal EstimatedTotalCostZar,
    IReadOnlyList<string> AdultSteps,
    IReadOnlyList<string> SafetyNotes,
    IReadOnlyList<DevelopmentMission> Missions,
    ShowPlan Show);

/// <summary>A mission without its key, order and minutes: the factory sets those from the request.</summary>
internal sealed record DevelopmentMission(
    Pillar Pillar,
    string Title,
    string CoachQuestion,
    string EvidencePrompt,
    IReadOnlyList<string> Skills,
    IReadOnlyList<string> Steps);
