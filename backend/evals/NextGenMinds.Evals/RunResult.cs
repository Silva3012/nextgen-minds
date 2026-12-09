namespace NextGenMinds.Evals;

/// <summary>Why a run ended before all its requests were done.</summary>
internal enum StopReason
{
    /// <summary>It did not: every request ran.</summary>
    None,

    /// <summary>The spend reached <c>--max-cost-usd</c>.</summary>
    CostCap,

    /// <summary>Ctrl+C.</summary>
    Cancelled,
}

internal sealed record RunResult(
    IReadOnlyList<RequestOutcome> Outcomes,
    IReadOnlyList<string> SkippedIds,
    StopReason Stopped)
{
    public decimal SpentUsd => Outcomes.Sum(outcome => outcome.CostUsd);
}
