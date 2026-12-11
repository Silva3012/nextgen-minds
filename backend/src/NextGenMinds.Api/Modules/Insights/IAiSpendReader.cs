namespace NextGenMinds.Api.Modules.Insights;

/// <summary>What other modules may ask Insights about AI spend. They never read <c>insights.AiCallLogs</c> themselves.</summary>
public interface IAiSpendReader
{
    /// <summary>Total cost in US dollars of every AI call made from <paramref name="fromInclusive"/> up to <paramref name="toExclusive"/>.</summary>
    Task<decimal> GetTotalCostUsdAsync(DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken);
}
