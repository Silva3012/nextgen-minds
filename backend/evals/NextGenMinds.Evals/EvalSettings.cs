namespace NextGenMinds.Evals;

/// <summary>What a generation run needs from configuration and the file system.</summary>
/// <param name="Model">The model the AI provider is set to use (named in the report).</param>
/// <param name="HasApiKey">Whether an API key is configured. Its value is never read here.</param>
/// <param name="EstimatedUsdPerRequest">See <see cref="CostEstimator"/>.</param>
/// <param name="RequestsPath">The request set to read.</param>
/// <param name="ReportsRoot">Where the report folder goes.</param>
internal sealed record EvalSettings(
    string Model,
    bool HasApiKey,
    decimal EstimatedUsdPerRequest,
    string RequestsPath,
    string ReportsRoot);
