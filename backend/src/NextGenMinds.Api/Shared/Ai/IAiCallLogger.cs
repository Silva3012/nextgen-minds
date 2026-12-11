namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// Where every model call is recorded (domain rule 8). The API stores each call in <c>insights.AiCallLogs</c>;
/// the evals runner and tools, which have no database, keep them in memory or write log entries.
/// </summary>
public interface IAiCallLogger
{
    Task LogAsync(AiCallRecord call, CancellationToken cancellationToken);
}
