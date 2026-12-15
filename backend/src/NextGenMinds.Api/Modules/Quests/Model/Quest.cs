namespace NextGenMinds.Api.Modules.Quests.Model;

/// <summary>
/// A Quest. Schema v1 is the original; v2 (S3.3) adds a required <c>coachQuestion</c> to every mission and limits the mission key.
/// The parser reads both; new Quests are v2.
/// </summary>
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
