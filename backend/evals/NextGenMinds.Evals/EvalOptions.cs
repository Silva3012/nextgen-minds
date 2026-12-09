namespace NextGenMinds.Evals;

/// <summary>What the command line asked for.</summary>
/// <param name="RatingsPath">When set: only summarise this ratings CSV, make no AI calls.</param>
/// <param name="OnlyIds">Run only these request ids (all when empty).</param>
/// <param name="Limit">Run only the first N requests.</param>
/// <param name="MaxCostUsd">Stop before the next request once the spend reaches this.</param>
/// <param name="RequestsPath">Override of <c>quest-set/requests.json</c>.</param>
/// <param name="ReportsRoot">Override of the <c>reports/</c> folder.</param>
internal sealed record EvalOptions(
    string? RatingsPath,
    IReadOnlyList<string> OnlyIds,
    int? Limit,
    decimal MaxCostUsd,
    string? RequestsPath,
    string? ReportsRoot)
{
    public const decimal DefaultMaxCostUsd = 0.50m;
}
