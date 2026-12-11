using Microsoft.Extensions.Logging;

namespace NextGenMinds.Api.Shared.Ai;

/// <summary>v1 <see cref="IAiCallLogger"/>: one structured log entry per call.</summary>
public sealed partial class LoggerAiCallLogger(ILogger<LoggerAiCallLogger> logger) : IAiCallLogger
{
    public Task LogAsync(AiCallRecord call, CancellationToken cancellationToken)
    {
        LogCall(
            call.Purpose,
            call.PromptVersion,
            call.Model,
            call.InputTokens,
            call.OutputTokens,
            call.CostUsd,
            (long)call.Latency.TotalMilliseconds,
            call.Outcome,
            call.RejectionCodes);
        return Task.CompletedTask;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "AI call {Purpose} prompt {PromptVersion} model {Model} tokens in {InputTokens} out {OutputTokens} cost USD {CostUsd} latency {LatencyMs} ms outcome {Outcome} rejection codes {RejectionCodes}")]
    private partial void LogCall(
        string purpose,
        string promptVersion,
        string model,
        long inputTokens,
        long outputTokens,
        decimal costUsd,
        long latencyMs,
        string outcome,
        IReadOnlyList<string> rejectionCodes);
}
