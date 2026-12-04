namespace NextGenMinds.Api.Modules.Quests.Model;

/// <summary>Quest schema v1. Mirrors "Reference: Quest schema (v1)" in the implementation plan.</summary>
public sealed record Quest(
    int SchemaVersion,
    string Title,
    string DrivingQuestion,
    string AgeBand,
    QuestLanguage Language,
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession,
    IReadOnlyList<Material> Materials,
    decimal EstimatedTotalCostZar,
    IReadOnlyList<string> AdultSteps,
    IReadOnlyList<string> SafetyNotes,
    IReadOnlyList<Mission> Missions,
    ShowPlan Show);
