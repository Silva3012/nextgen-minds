using System.Globalization;
using System.Text;

namespace NextGenMinds.Evals;

/// <summary>Writes <see cref="EvalSummary"/> as <c>summary.md</c>.</summary>
internal static class SummaryMarkdown
{
    public static string Render(EvalSummary summary)
    {
        var text = new StringBuilder();
        text.AppendLine("# Quest generator eval").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"- Model: `{summary.Model}`");
        text.AppendLine(CultureInfo.InvariantCulture, $"- Prompts: {string.Join("; ", summary.PromptVersions.Select(pair => $"{pair.Key} {pair.Value}"))}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- Date (UTC): {summary.GeneratedAtUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
        if (summary.IsSubset)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- Subset: {summary.RequestsPlanned} of {summary.RequestsInSet} requests. A smoke run: its result is not M0 evidence.");
        }

        text.AppendLine(CultureInfo.InvariantCulture, $"- Requests run: {summary.RequestsRun} of {summary.RequestsPlanned}");
        if (summary.SkippedRequestIds.Count > 0)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- Stopped early because {summary.StoppedBecause}. Not run: {string.Join(", ", summary.SkippedRequestIds)}");
        }

        text.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"## Result: {summary.Headline}").AppendLine();
        if (summary.Verdict == Verdicts.Incomplete)
        {
            text.AppendLine("The run stopped early, so it does not say whether the bar was met. The pass rate below covers only the requests that ran.").AppendLine();
        }

        text.AppendLine(CultureInfo.InvariantCulture, $"- Pass rate (a Quest came back, no edits): {Count(summary.Passed, summary.RequestsRun)} = {Percent(summary.PassRate)}; the bar is {Percent(summary.Bar)}.");
        text.AppendLine(CultureInfo.InvariantCulture, $"- First-attempt pass rate (no retry needed): {Count(summary.PassedFirstAttempt, summary.RequestsRun)} = {Percent(summary.FirstAttemptPassRate)}");
        text.AppendLine("- This is the machine's half of the bar. The other half is the human ratings (`--ratings`).").AppendLine();

        text.AppendLine("## Rejections by attempt").AppendLine();
        if (summary.RejectionCodesByAttempt.Count == 0)
        {
            text.AppendLine("None: no draft was rejected.").AppendLine();
        }
        else
        {
            foreach (var (attempt, codes) in summary.RejectionCodesByAttempt)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- Attempt {attempt}: {string.Join(", ", codes.Select(pair => $"`{pair.Key}` x{pair.Value}"))}");
            }

            text.AppendLine();
        }

        AppendCoachQuestions(text, summary.CoachQuestions);
        AppendFailures(text, summary);

        text.AppendLine("## Cost and time").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"- Total cost: US${Usd(summary.Cost.TotalUsd)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- Per Quest returned: {(summary.Cost.CostPerQuestUsd is { } perQuest ? "US$" + Usd(perQuest) : "n/a")}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- Per request: US${Usd(summary.Cost.CostPerRequestUsd)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- Time per request: median {Seconds(summary.Latency.MedianSecondsPerRequest)}, longest {Seconds(summary.Latency.MaxSecondsPerRequest)}").AppendLine();

        text.AppendLine("## Requests").AppendLine();
        text.AppendLine("Sessions needed = sessions the missions take when packed in order, against sessions asked for. A metric only; it does not fail a request.").AppendLine();
        text.AppendLine("| Request | Interests | Sessions asked | Result | Attempts | Missions | Sessions needed | Cost (USD) | Time |");
        text.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var row in summary.Requests)
        {
            text.AppendLine(string.Join(
                " | ",
                $"| {row.Id}",
                string.Join(", ", row.Interests),
                $"{row.SessionsRequested} x {row.MinutesPerSession} min",
                row.Result,
                row.Attempts.ToString(CultureInfo.InvariantCulture),
                row.Missions?.ToString(CultureInfo.InvariantCulture) ?? "-",
                row.SessionsNeeded?.ToString(CultureInfo.InvariantCulture) ?? "-",
                Usd(row.CostUsd),
                $"{Seconds(row.LatencySeconds)} |"));
        }

        return text.ToString();
    }

    private static void AppendCoachQuestions(StringBuilder text, CoachQuestionSummary coach)
    {
        text.AppendLine("## Coach questions").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"- Coach-question pass rate, first attempt (no `coach.*` rejection): {Count(coach.FirstAttemptPassed, coach.FirstAttemptRequests)} = {Percent(coach.FirstAttemptPassRate)}; the bar is {Percent(coach.Bar)}.");
        text.AppendLine(CultureInfo.InvariantCulture, $"- Quests returned with a coach question on every mission: {Count(coach.QuestsWithEveryQuestion, coach.QuestsReturned)} = {Percent(coach.FinalPassRate)}");
        text.AppendLine(coach.RejectionCodes.Count == 0
            ? "- Coach rules broken: none."
            : "- Coach rules broken (drafts): " + string.Join(", ", coach.RejectionCodes.Select(pair => $"`{pair.Key}` x{pair.Value}")));
        text.AppendLine("- Read the questions themselves in `quests/<id>.md`. The rules check the shape, not whether the question is a good one.").AppendLine();
    }

    private static void AppendFailures(StringBuilder text, EvalSummary summary)
    {
        text.AppendLine("## Failures").AppendLine();
        if (summary.FailureCodes.Count == 0)
        {
            text.AppendLine("None: every request returned a Quest.").AppendLine();
        }
        else
        {
            foreach (var (code, count) in summary.FailureCodes)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- `{code}` x{count}");
            }

            text.AppendLine();
        }

        text.AppendLine("## Safety flags").AppendLine();
        if (summary.SafetyFlags.Count == 0)
        {
            text.AppendLine("None.").AppendLine();
        }
        else
        {
            foreach (var flag in summary.SafetyFlags)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- `{flag.RequestId}`: {string.Join(" / ", flag.Concerns)}");
            }

            text.AppendLine();
        }

        text.AppendLine("## Request fidelity failures").AppendLine();
        if (summary.FidelityFailures.Count == 0)
        {
            text.AppendLine("None: every Quest kept the sessions, minutes and interests asked for.").AppendLine();
        }
        else
        {
            foreach (var failure in summary.FidelityFailures)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- `{failure.RequestId}` attempt {failure.Attempt}: {string.Join(", ", failure.Codes)}");
            }

            text.AppendLine();
        }
    }

    private static string Count(int part, int whole) => $"{part} of {whole}";

    private static string Percent(double share) => (share * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    private static string Usd(decimal amount) => amount.ToString("0.0000", CultureInfo.InvariantCulture);

    private static string Seconds(double seconds) => seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";
}
