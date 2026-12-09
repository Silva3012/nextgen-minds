using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.Evals;

/// <summary>
/// Estimates what a run will cost before it starts. The base is the S0.3 live run on Haiku 5.5 (US$0.0046 for one
/// Quest with a retry and a safety review), rounded up to US$0.005, and scaled by the configured prices so a switch
/// to a dearer model changes the estimate. It is a guide; the cap in <c>--max-cost-usd</c> is what protects the budget.
/// </summary>
internal static class CostEstimator
{
    public const decimal HaikuUsdPerRequest = 0.005m;

    private const decimal HaikuInputPrice = 0.10m;
    private const decimal HaikuOutputPrice = 0.50m;

    public static decimal PerRequestUsd(AnthropicOptions options) =>
        HaikuUsdPerRequest
        * (options.InputPricePerMillionTokensUsd + options.OutputPricePerMillionTokensUsd)
        / (HaikuInputPrice + HaikuOutputPrice);
}
