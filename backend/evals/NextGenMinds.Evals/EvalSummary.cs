namespace NextGenMinds.Evals;

/// <summary>Every number in <c>summary.md</c> and <c>summary.json</c>.</summary>
internal sealed record EvalSummary(
    string Model,
    IReadOnlyDictionary<string, string> PromptVersions,
    DateTimeOffset GeneratedAtUtc,
    int RequestsPlanned,
    int RequestsRun,
    string StoppedBecause,
    IReadOnlyList<string> SkippedRequestIds,
    int Passed,
    double PassRate,
    int PassedFirstAttempt,
    double FirstAttemptPassRate,
    double Bar,
    string Verdict,
    string Headline,
    int RequestsInSet,
    bool IsSubset,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> RejectionCodesByAttempt,
    IReadOnlyDictionary<string, int> FailureCodes,
    IReadOnlyList<SafetyFlag> SafetyFlags,
    IReadOnlyList<FidelityFailure> FidelityFailures,
    CostSummary Cost,
    LatencySummary Latency,
    IReadOnlyList<RequestRow> Requests);

internal sealed record SafetyFlag(string RequestId, IReadOnlyList<string> Concerns);

/// <summary>An attempt that the request-fidelity check rejected.</summary>
internal sealed record FidelityFailure(string RequestId, int Attempt, IReadOnlyList<string> Codes);

/// <param name="CostPerQuestUsd">Total spend divided by the Quests returned; null when none were.</param>
internal sealed record CostSummary(decimal TotalUsd, decimal? CostPerQuestUsd, decimal CostPerRequestUsd);

internal sealed record LatencySummary(double MedianSecondsPerRequest, double MaxSecondsPerRequest);

/// <param name="Result"><c>quest</c> or the failure code.</param>
/// <param name="Missions">Missions in the Quest; null when there was none.</param>
/// <param name="SessionsNeeded">Sessions the missions need when packed in order (as <c>TimeRule</c> does); null when no Quest.</param>
internal sealed record RequestRow(
    string Id,
    IReadOnlyList<string> Interests,
    int SessionsRequested,
    int MinutesPerSession,
    string Result,
    int Attempts,
    int? Missions,
    int? SessionsNeeded,
    decimal CostUsd,
    double LatencySeconds);
