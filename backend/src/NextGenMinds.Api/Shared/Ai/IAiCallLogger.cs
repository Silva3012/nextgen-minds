namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// Where every model call is recorded. v1 writes structured log entries; a database-backed
/// implementation (<c>AiCallLog</c>) replaces it when the Insights module arrives.
/// </summary>
public interface IAiCallLogger
{
    void Log(AiCallRecord call);
}
