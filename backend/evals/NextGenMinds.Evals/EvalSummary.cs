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
    CoachQuestionSummary CoachQuestions,
    CostSummary Cost,
    LatencySummary Latency,
    IReadOnlyList<RequestRow> Requests);

/// <summary>
/// How well the generator wrote the coach questions (S3.3). A draft "fails" the coach rules when the validator rejected it with a
/// <c>coach.*</c> code (one question, short, open, no personal details). The final rate counts Quests that came back with a question on every mission.
/// </summary>
/// <param name="FirstAttemptPassed">Requests whose first draft had no <c>coach.*</c> rejection.</param>
/// <param name="FirstAttemptRequests">Requests whose first draft reached the validator (a provider failure on attempt 1 is not counted).</param>
/// <param name="FirstAttemptPassRate">Share of those requests; 0 when there were none.</param>
/// <param name="QuestsWithEveryQuestion">Returned Quests with a non-blank coach question on every mission.</param>
/// <param name="QuestsReturned">Quests returned.</param>
/// <param name="FinalPassRate">Share of returned Quests that have one on every mission; 0 when none were returned.</param>
/// <param name="Bar">The same 80% bar as the rest of the machine pass.</param>
/// <param name="RejectionCodes"><c>coach.*</c> rejection codes over every attempt, with how many drafts broke each.</param>
internal sealed record CoachQuestionSummary(
    int FirstAttemptPassed,
    int FirstAttemptRequests,
    double FirstAttemptPassRate,
    int QuestsWithEveryQuestion,
    int QuestsReturned,
    double FinalPassRate,
    double Bar,
    IReadOnlyDictionary<string, int> RejectionCodes);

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
