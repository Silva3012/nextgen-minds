using NextGenMinds.Api.Modules.Insights.Model;

namespace NextGenMinds.Api.Modules.Insights;

/// <summary>
/// The one way other modules tell Insights that something happened (D-030). They never touch <c>insights.UsageEvents</c>.
/// </summary>
public interface IUsageEvents
{
    /// <summary>
    /// Stores the event and saves on the request's own DbContext, so it commits together with whatever the caller has already
    /// staged, and inside the caller's open transaction when there is one. The event is therefore true exactly when the fact
    /// is: it is neither lost when the action succeeds nor kept when the action rolls back. Then it is logged and counted.
    /// The log line and the metric are emitted when the event is staged, before the caller commits. If the caller's commit then
    /// fails, telemetry can count an event the table does not have. The table is the source of truth for pilot numbers; telemetry
    /// is for dashboards (D-030).
    /// </summary>
    Task RecordAsync(UsageEventKind kind, Guid familyId, Guid? childId, Guid? subjectId, CancellationToken cancellationToken);
}
