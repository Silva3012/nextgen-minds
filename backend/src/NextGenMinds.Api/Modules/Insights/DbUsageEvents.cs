using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Insights;

/// <summary>Stores usage events through the request's DbContext (see <see cref="IUsageEvents"/>). Logs ids only.</summary>
public sealed partial class DbUsageEvents(
    AppDbContext db,
    UsageMetrics metrics,
    TimeProvider timeProvider,
    ILogger<DbUsageEvents> logger) : IUsageEvents
{
    public async Task RecordAsync(UsageEventKind kind, Guid familyId, Guid? childId, Guid? subjectId, CancellationToken cancellationToken)
    {
        db.UsageEvents.Add(new UsageEvent
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            ChildId = childId,
            Kind = kind,
            SubjectId = subjectId,
            OccurredAt = timeProvider.GetUtcNow(),
        });
        await db.SaveChangesAsync(cancellationToken);

        // Emitted now, before the caller commits: telemetry may count an event the table lacks if that commit fails (D-030).
        LogUsage(kind, familyId);
        metrics.CountEvent(kind);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Usage {Kind} family {FamilyId}")]
    private partial void LogUsage(UsageEventKind kind, Guid familyId);
}
