using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Insights;

public sealed partial class QuestCostReporter(AppDbContext db, UsageMetrics metrics, ILogger<QuestCostReporter> logger) : IQuestCostReporter
{
    public async Task<decimal> ReportAsync(Guid questRequestId, Guid? questId, CancellationToken cancellationToken)
    {
        var cost = await db.AiCallLogs
            .AsNoTracking()
            .Where(log => log.QuestRequestId == questRequestId)
            .SumAsync(log => log.CostUsd, cancellationToken);

        if (questId is { } id)
        {
            LogQuestCost(id, cost);
        }
        else
        {
            LogFailedRequestCost(questRequestId, cost);
        }

        metrics.RecordQuestCost(cost);
        return cost;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest {QuestId} cost {CostUsd}")]
    private partial void LogQuestCost(Guid questId, decimal costUsd);

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest request {QuestRequestId} made no Quest and cost {CostUsd}")]
    private partial void LogFailedRequestCost(Guid questRequestId, decimal costUsd);
}
