namespace NextGenMinds.Api.Modules.Insights;

/// <summary>Adds up what one Quest request cost in AI calls, retries and safety review included, and reports it.</summary>
public interface IQuestCostReporter
{
    /// <summary>
    /// Sums the AI calls made for the request, logs <c>Quest {QuestId} cost {CostUsd}</c> (or, when no Quest came out of it,
    /// the request's id) and records the cost metric. Returns the total in US dollars.
    /// </summary>
    Task<decimal> ReportAsync(Guid questRequestId, Guid? questId, CancellationToken cancellationToken);
}
