using System.Globalization;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Evals;

/// <summary>
/// A paid run: pick the requests, state the cost, run them under the cap, write the report.
/// Exit codes: 0 the bar was met, 1 it was not, 2 the run could not start (bad input or no API key),
/// 3 the run stopped early (cost cap or Ctrl+C) so it says nothing about the bar. A subset run (<c>--only</c>/<c>--limit</c>)
/// uses the same codes as a full run; its headline and summary say it is not M0 evidence.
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
            return ExitCodes.CouldNotRun;
        }

        if (!settings.HasApiKey)
        {
            await error.WriteLineAsync("No API key found, so nothing was run and nothing was spent. Set it with:");
            await error.WriteLineAsync(SetKeyCommand);
            return ExitCodes.CouldNotRun;
        }

        var selected = requests.Value.Requests;
        var estimate = selected.Count * settings.EstimatedUsdPerRequest;
        await output.WriteLineAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"{selected.Count} request(s) with {settings.Model}. Estimated cost about US${estimate:0.000} (US${settings.EstimatedUsdPerRequest:0.000} each). Spending cap US${options.MaxCostUsd:0.00}."));
        if (estimate > options.MaxCostUsd)
        {
            await output.WriteLineAsync("The estimate is above the cap, so the run will stop early (it stops before a request that would take the spend over the cap).");
        }

        var started = time.GetUtcNow();
        var run = await runner.RunAsync(selected, options.MaxCostUsd, outcome => Progress(outcome, selected.Count), cancellationToken, settings.EstimatedUsdPerRequest);

        var summary = SummaryBuilder.Build(new RunInfo(settings.Model, started, selected.Count, requests.Value.SetSize), run);
        var folder = await ReportWriter.WriteAsync(
            options.ReportsRoot ?? settings.ReportsRoot,
            summary,
            run.Outcomes,
            CancellationToken.None);

        await output.WriteLineAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"{summary.Passed} of {summary.RequestsRun} requests gave a Quest ({summary.PassRate:P0}); the bar is {summary.Bar:P0}: {summary.Headline}. Spent US${summary.Cost.TotalUsd:0.0000}."));
        if (run.Stopped != StopReason.None)
        {
            await output.WriteLineAsync($"The run stopped early because {summary.StoppedBecause}; {run.SkippedIds.Count} request(s) were not run.");
        }

        await output.WriteLineAsync($"Report: {folder}");
        return summary.Verdict switch
        {
            Verdicts.Pass => ExitCodes.BarMet,
            Verdicts.Incomplete => ExitCodes.Incomplete,
            _ => ExitCodes.BarNotMet,
        };
    }

    private async Task<Result<Selection, string>> SelectRequestsAsync(EvalOptions options, CancellationToken cancellationToken)
    {
        var path = options.RequestsPath ?? settings.RequestsPath;
        if (!File.Exists(path))
        {
            return Result<Selection, string>.Failure($"Could not find the request set: {path}");
        }

        var all = RequestSetLoader.Load(await File.ReadAllTextAsync(path, cancellationToken));
        if (all.IsFailure)
        {
            return Result<Selection, string>.Failure(all.Error);
        }

        var chosen = RequestSetLoader.Select(all.Value, options.OnlyIds, options.Limit);
        return chosen.IsFailure
            ? Result<Selection, string>.Failure(chosen.Error)
            : Result<Selection, string>.Success(new Selection(chosen.Value, all.Value.Count));
    }

    private void Progress(RequestOutcome outcome, int total) =>
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"  {outcome.Request.Id}: {outcome.Failure?.Code ?? "quest"} ({outcome.Attempts.Count} attempt(s), US${outcome.CostUsd:0.0000}, {outcome.Latency.TotalSeconds:0.0} s) of {total}"));
}

/// <summary>The requests chosen for a run and how many the whole set holds.</summary>
internal sealed record Selection(IReadOnlyList<EvalRequest> Requests, int SetSize);
