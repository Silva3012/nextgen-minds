using NextGenMinds.Api.Modules.Quests.Generation;

namespace NextGenMinds.Evals;

/// <summary>
/// Runs the real pipeline once per request, one after the other. Before each request it stops if the spend so far
/// plus the estimated cost of that request would go over the cap, so the cap is not overshot unless a request costs
/// more than estimated. When a capturing reviewer is given, a request that ends as unsafe keeps the Quest the review blocked.
/// </summary>
internal sealed class EvalRunner(IQuestGenerationPipeline pipeline, CollectingAiCallLogger calls, CapturingSafetyReviewer? reviewer = null)
{
    public async Task<RunResult> RunAsync(
        IReadOnlyList<EvalRequest> requests,
        decimal maxCostUsd,
        Action<RequestOutcome>? onFinished,
        CancellationToken cancellationToken,
        decimal estimatedUsdPerRequest = 0m)
    {
        var outcomes = new List<RequestOutcome>();
        var spent = 0m;

        for (var i = 0; i < requests.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return new RunResult(outcomes, Skipped(requests, i), StopReason.Cancelled);
            }

            if (spent >= maxCostUsd || spent + estimatedUsdPerRequest > maxCostUsd)
            {
                return new RunResult(outcomes, Skipped(requests, i), StopReason.CostCap);
            }

            var request = requests[i];
            try
            {
                var result = await pipeline.GenerateAsync(request.ToQuestRequest(), cancellationToken);
                var reviewed = reviewer?.Drain();
                var outcome = new RequestOutcome(
                    request,
                    result.IsSuccess ? result.Value : null,
                    result.IsFailure ? result.Error : null,
                    calls.Drain(),
                    result.IsFailure && result.Error.Code == QuestGenerationErrorCodes.Unsafe ? reviewed : null);
                outcomes.Add(outcome);
                spent += outcome.CostUsd;
                onFinished?.Invoke(outcome);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                calls.Drain();
                reviewer?.Drain();
                return new RunResult(outcomes, Skipped(requests, i), StopReason.Cancelled);
            }
        }

        return new RunResult(outcomes, [], StopReason.None);
    }

    private static List<string> Skipped(IReadOnlyList<EvalRequest> requests, int from) =>
        requests.Skip(from).Select(request => request.Id).ToList();
}
