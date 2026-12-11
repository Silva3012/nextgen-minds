namespace NextGenMinds.Api.Modules.Insights.Model;

/// <summary>
/// One model call (domain rule 8). Holds numbers and stable words only: no prompt, no reply, no family, no child.
/// </summary>
public sealed class AiCallLog
{
    public Guid Id { get; init; }

    public string Purpose { get; init; } = string.Empty;

    public string PromptVersion { get; init; } = string.Empty;

    public string Model { get; init; } = string.Empty;

    public long InputTokens { get; init; }

    public long OutputTokens { get; init; }

    public decimal CostUsd { get; init; }

    public long LatencyMs { get; init; }

    public string Outcome { get; init; } = string.Empty;

    /// <summary>Stable codes of the rules a rejected draft broke. Empty for every other call.</summary>
    public string[] RejectionCodes { get; init; } = [];

    public DateTimeOffset CreatedAt { get; init; }
}
