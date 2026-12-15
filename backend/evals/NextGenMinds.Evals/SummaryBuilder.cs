using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.Evals;

/// <summary>Turns a run's results into the numbers in the report.</summary>
internal static class SummaryBuilder
{
    /// <summary>The M0 bar: at least this share of requests must give a Quest that needs no edits.</summary>
    public const double Bar = 0.8;

    public static EvalSummary Build(RunInfo info, RunResult run)
    {
        var outcomes = run.Outcomes;
        var passed = outcomes.Count(outcome => outcome.Passed);
        var firstAttempt = outcomes.Count(outcome => outcome.PassedFirstAttempt);
        var passRate = Rate(passed, outcomes.Count);
        var totalCost = outcomes.Sum(outcome => outcome.CostUsd);
        var seconds = outcomes.Select(outcome => outcome.Latency.TotalSeconds).Order().ToList();

        var verdict = run.Stopped != StopReason.None ? Verdicts.Incomplete
            : outcomes.Count > 0 && passRate >= Bar ? Verdicts.Pass
            : Verdicts.Fail;

        return new EvalSummary(
            info.Model,
            PromptVersions(outcomes),
            info.StartedAtUtc,
            info.RequestsPlanned,
            outcomes.Count,
            run.Stopped switch
            {
                StopReason.CostCap => "the cost cap was reached",
                StopReason.Cancelled => "the run was cancelled",
                _ => "nothing: every request ran",
            },
            run.SkippedIds,
            passed,
            passRate,
            firstAttempt,
            Rate(firstAttempt, outcomes.Count),
            Bar,
            verdict,
            info.IsSubset ? $"{verdict} (subset: {info.RequestsPlanned} of {info.SetSize}, not M0 evidence)" : verdict,
            info.SetSize,
            info.IsSubset,
            RejectionCodesByAttempt(outcomes),
            outcomes
                .Where(outcome => outcome.Failure is not null)
                .GroupBy(outcome => outcome.Failure!.Code)
                .ToDictionary(group => group.Key, group => group.Count()),
            outcomes
                .Where(outcome => outcome.Failure?.Code == QuestGenerationErrorCodes.Unsafe)
                .Select(outcome => new SafetyFlag(outcome.Request.Id, outcome.Failure!.Reasons))
                .ToList(),
            FidelityFailures(outcomes),
            Coach(outcomes),
            new CostSummary(
                totalCost,
                passed > 0 ? totalCost / passed : null,
                outcomes.Count > 0 ? totalCost / outcomes.Count : 0m),
            new LatencySummary(Median(seconds), seconds.Count > 0 ? seconds[^1] : 0),
            outcomes.Select(Row).ToList());
    }

    private static RequestRow Row(RequestOutcome outcome) => new(
        outcome.Request.Id,
        outcome.Request.Interests,
        outcome.Request.Sessions,
        outcome.Request.MinutesPerSession,
        outcome.Failure?.Code ?? "quest",
        outcome.Attempts.Count,
        outcome.Quest?.Missions.Count,
        outcome.Quest is null ? null : MissionPacking.SessionsNeeded(outcome.Quest),
        outcome.CostUsd,
        outcome.Latency.TotalSeconds);

    private static Dictionary<string, string> PromptVersions(IReadOnlyList<RequestOutcome> outcomes) =>
        outcomes
            .SelectMany(outcome => outcome.Calls)
            .GroupBy(call => call.Purpose)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => string.Join(", ", group.Select(call => call.PromptVersion).Distinct().Order(StringComparer.Ordinal)));

    // Attempt number (as text, for JSON keys) -> rejection code -> how many requests broke it on that attempt.
    private static Dictionary<string, IReadOnlyDictionary<string, int>> RejectionCodesByAttempt(
        IReadOnlyList<RequestOutcome> outcomes) =>
        outcomes
            .SelectMany(outcome => outcome.Attempts.Select((call, index) => (Attempt: index + 1, call.RejectionCodes)))
            .Where(item => item.RejectionCodes.Count > 0)
            .GroupBy(item => item.Attempt)
            .OrderBy(group => group.Key)
            .ToDictionary(
                group => group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
                group => (IReadOnlyDictionary<string, int>)group
                    .SelectMany(item => item.RejectionCodes)
                    .GroupBy(code => code, StringComparer.Ordinal)
                    .OrderByDescending(codeGroup => codeGroup.Count())
                    .ThenBy(codeGroup => codeGroup.Key, StringComparer.Ordinal)
                    .ToDictionary(codeGroup => codeGroup.Key, codeGroup => codeGroup.Count()));

    private static CoachQuestionSummary Coach(IReadOnlyList<RequestOutcome> outcomes)
    {
        const string prefix = "coach.";
        // A first draft that failed parsing (any "schema." code, including a v1 draft with no coach questions) never
        // reached the coach rules, so it says nothing about them. It is left out of the denominator, not counted as a pass.
        var firstDrafts = outcomes
            .Select(outcome => outcome.Attempts.Count > 0 ? outcome.Attempts[0] : null)
            .Where(call => call is not null && call.Outcome is AiCallOutcomes.Succeeded or AiCallOutcomes.Rejected)
            .Where(call => !call!.RejectionCodes.Any(code => code.StartsWith("schema.", StringComparison.Ordinal)))
            .ToList();
        var firstPassed = firstDrafts.Count(call => !call!.RejectionCodes.Any(code => code.StartsWith(prefix, StringComparison.Ordinal)));
        var returned = outcomes.Where(outcome => outcome.Quest is not null).ToList();
        var complete = returned.Count(outcome => outcome.Quest!.Missions.All(mission => !string.IsNullOrWhiteSpace(mission.CoachQuestion)));

        return new CoachQuestionSummary(
            firstPassed,
            firstDrafts.Count,
            Rate(firstPassed, firstDrafts.Count),
            complete,
            returned.Count,
            Rate(complete, returned.Count),
            Bar,
            outcomes
                .SelectMany(outcome => outcome.Attempts)
                .SelectMany(call => call.RejectionCodes.Where(code => code.StartsWith(prefix, StringComparison.Ordinal)).Distinct())
                .GroupBy(code => code, StringComparer.Ordinal)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Count()));
    }

    private static List<FidelityFailure> FidelityFailures(IReadOnlyList<RequestOutcome> outcomes) =>
        outcomes
            .SelectMany(outcome => outcome.Attempts.Select((call, index) => new FidelityFailure(
                outcome.Request.Id,
                index + 1,
                call.RejectionCodes.Where(code => code.StartsWith("request.", StringComparison.Ordinal)).ToList())))
            .Where(failure => failure.Codes.Count > 0)
            .ToList();

    private static double Rate(int part, int whole) => whole == 0 ? 0 : (double)part / whole;

    private static double Median(List<double> sorted) => sorted.Count switch
    {
        0 => 0,
        _ when sorted.Count % 2 == 1 => sorted[sorted.Count / 2],
        _ => (sorted[(sorted.Count / 2) - 1] + sorted[sorted.Count / 2]) / 2,
    };
}
