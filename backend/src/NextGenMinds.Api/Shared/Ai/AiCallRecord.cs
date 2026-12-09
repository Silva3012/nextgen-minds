namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// One model call, as it is logged (domain rule 8). It never holds the prompt, the reply or any child data.
/// </summary>
/// <param name="Purpose">Why the call was made, see <see cref="AiPurposes"/>.</param>
/// <param name="PromptVersion">Version of the prompt template used, for example <c>v1</c>.</param>
/// <param name="Model">Model id the call was sent to.</param>
/// <param name="InputTokens">Input tokens billed (0 when the provider never answered).</param>
/// <param name="OutputTokens">Output tokens billed, thinking included.</param>
/// <param name="CostUsd">Cost in US dollars, worked out from the configured prices.</param>
/// <param name="Latency">Wall-clock time of the call.</param>
/// <param name="Outcome">How the call ended, see <see cref="AiCallOutcomes"/>.</param>
public sealed record AiCallRecord(
    string Purpose,
    string PromptVersion,
    string Model,
    long InputTokens,
    long OutputTokens,
    decimal CostUsd,
    TimeSpan Latency,
    string Outcome)
{
    /// <summary>
    /// Stable codes of the rules a rejected draft broke (for example <c>time.sessionsExceeded</c>). Codes only: no text,
    /// no Quest content, no child data. Empty for every call that was not rejected.
    /// </summary>
    public IReadOnlyList<string> RejectionCodes { get; init; } = [];
}
