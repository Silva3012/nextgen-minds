using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Insights;

/// <summary>
/// Stores every model call in <c>insights.AiCallLogs</c>. The pipeline is a singleton, so each call gets its own scope
/// and its own DbContext. The record never holds a prompt, a reply or child data, so neither does the row.
/// </summary>
public sealed class DbAiCallLogger(IServiceScopeFactory scopeFactory, TimeProvider timeProvider) : IAiCallLogger
{
    public async Task LogAsync(AiCallRecord call, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AiCallLogs.Add(new AiCallLog
        {
            Id = Guid.NewGuid(),
            Purpose = call.Purpose,
            PromptVersion = call.PromptVersion,
            Model = call.Model,
            InputTokens = call.InputTokens,
            OutputTokens = call.OutputTokens,
            CostUsd = call.CostUsd,
            LatencyMs = (long)call.Latency.TotalMilliseconds,
            Outcome = call.Outcome,
            RejectionCodes = [.. call.RejectionCodes],
            QuestRequestId = AiCallCorrelation.CurrentQuestRequestId,
            CreatedAt = timeProvider.GetUtcNow(),
        });
        // The call has already been paid for: record it even when the app is stopping (rule 8 and the cost cap).
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
