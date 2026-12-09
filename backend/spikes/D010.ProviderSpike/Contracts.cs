namespace D010.ProviderSpike;

/// <summary>One model to try, from providers.json.</summary>
internal sealed record ProviderConfig(
    string Name,
    string Kind,
    string Model,
    string Effort,
    decimal InputUsdPerM,
    decimal OutputUsdPerM);

internal sealed record ProvidersFile(IReadOnlyList<ProviderConfig> Providers);

/// <summary>A fixed Quest request, from requests.json.</summary>
internal sealed record SpikeRequest(
    string Id,
    string Language,
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession);

internal sealed record ChatTurn(string Role, string Content);

/// <summary>What one model call returned. Text is null when the call failed.</summary>
internal sealed record ProviderReply(
    string? Text,
    int InputTokens,
    int OutputTokens,
    TimeSpan Latency,
    string StopReason,
    string? Error);

/// <summary>The spike's narrow seam: one structured-output chat call. S0.3 builds the real IQuestGenerator.</summary>
internal interface IChatProvider
{
    Task<ProviderReply> CompleteAsync(string system, IReadOnlyList<ChatTurn> turns, CancellationToken cancellationToken);
}
