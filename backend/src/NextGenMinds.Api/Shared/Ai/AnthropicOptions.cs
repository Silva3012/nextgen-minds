using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// Settings for the Anthropic provider (D-010). Section <c>Ai:Anthropic</c>. Swapping the model (for example to Sonnet)
/// is a configuration change. The API key comes from user-secrets or the <c>Ai__Anthropic__ApiKey</c> environment
/// variable, never from a committed file.
/// </summary>
public sealed class AnthropicOptions
{
    public const string SectionName = "Ai:Anthropic";

    /// <summary>
    /// The API key. Not checked at start-up (tests and CI have none); a call without a key fails with
    /// the <c>notConfigured</c> outcome.
    /// </summary>
    public string? ApiKey { get; init; }

    [Required]
    public string Model { get; init; } = "claude-haiku-5-5";

    /// <summary>How hard the model thinks: low, medium, high or max. Haiku 5.5 defaults to medium.</summary>
    [AllowedValues("low", "medium", "high", "max")]
    public string Effort { get; init; } = "medium";

    /// <summary>Upper limit on output tokens, thinking included.</summary>
    [Range(1_000, 64_000)]
    public int MaxTokens { get; init; } = 16_000;

    /// <summary>A call that takes longer than this counts as a failed attempt. D-010: 10 minutes.</summary>
    [Range(1, 3_600)]
    public int TimeoutSeconds { get; init; } = 600;

    /// <summary>USD per 1M input tokens. Haiku 5.5: 0.10.</summary>
    [Range(0, 1_000)]
    public decimal InputPricePerMillionTokensUsd { get; init; } = 0.10m;

    /// <summary>USD per 1M output tokens. Haiku 5.5: 0.50.</summary>
    [Range(0, 1_000)]
    public decimal OutputPricePerMillionTokensUsd { get; init; } = 0.50m;
}
