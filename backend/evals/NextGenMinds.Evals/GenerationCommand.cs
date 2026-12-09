using System.Globalization;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Evals;

/// <summary>
/// A paid run: pick the requests, state the cost, run them under the cap, write the report.
/// Exit codes: 0 the bar was met, 1 it was not, 2 the run could not start (bad input or no API key).
/// </summary>
internal sealed class GenerationCommand(
    EvalRunner runner,
    EvalSettings settings,
    TimeProvider time,
    TextWriter output,
    TextWriter error)
{
    public const string SetKeyCommand =
        "dotnet user-secrets set \"Ai:Anthropic:ApiKey\" \"<your key>\" --project backend/evals/NextGenMinds.Evals";

    public async Task<int> ExecuteAsync(EvalOptions options, CancellationToken cancellationToken)
    {
        var requests = await SelectRequestsAsync(options, cancellationToken);
        if (requests.IsFailure)
        {
            await error.WriteLineAsync(requests.Error);
            return 2;
        }

        if (!settings.HasApiKey)
        {
            await error.WriteLineAsync("No API key found, so nothing was run and nothing was spent. Set it with:");
            await error.WriteLineAsync(SetKeyCommand);
            return 2;
        }

        var selected = requests.Value;
        var estimate = selected.Count * settings.EstimatedUsdPerRequest;
        await output.WriteLineAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"{selected.Count} request(s) with {settings.Model}. Estimated cost about US${estimate:0.000} (US${settings.EstimatedUsdPerRequest:0.000} each). Spending cap US${options.MaxCostUsd:0.00}."));
        if (estimate > options.MaxCostUsd)
        {
            await output.WriteLineAsync("The estimate is above the cap, so the run will stop early.");
        }

        var started = time.GetUtcNow();
        var run = await runner.RunAsync(selected, options.MaxCostUsd, outcome => Progress(outcome, selected.Count), cancellationToken);

        var summary = SummaryBuilder.Build(new RunInfo(settings.Model, started, selected.Count), run);
        var folder = await ReportWriter.WriteAsync(
            options.ReportsRoot ?? settings.ReportsRoot,
            summary,
            run.Outcomes,
            CancellationToken.None);

        await output.WriteLineAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"{summary.Passed} of {summary.RequestsRun} requests gave a Quest ({summary.PassRate:P0}); the bar is {summary.Bar:P0}: {summary.Verdict}. Spent US${summary.Cost.TotalUsd:0.0000}."));
        if (run.Stopped != StopReason.None)
        {
            await output.WriteLineAsync($"The run stopped early because {summary.StoppedBecause}; {run.SkippedIds.Count} request(s) were not run.");
        }

        await output.WriteLineAsync($"Report: {folder}");
        return summary.Verdict == "PASS" ? 0 : 1;
    }

    private async Task<Result<IReadOnlyList<EvalRequest>, string>> SelectRequestsAsync(EvalOptions options, CancellationToken cancellationToken)
    {
        var path = options.RequestsPath ?? settings.RequestsPath;
        if (!File.Exists(path))
        {
            return Result<IReadOnlyList<EvalRequest>, string>.Failure($"Could not find the request set: {path}");
        }

        var all = RequestSetLoader.Load(await File.ReadAllTextAsync(path, cancellationToken));
        return all.IsFailure ? all : RequestSetLoader.Select(all.Value, options.OnlyIds, options.Limit);
    }

    private void Progress(RequestOutcome outcome, int total) =>
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"  {outcome.Request.Id}: {outcome.Failure?.Code ?? "quest"} ({outcome.Attempts.Count} attempt(s), US${outcome.CostUsd:0.0000}, {outcome.Latency.TotalSeconds:0.0} s) of {total}"));
}
