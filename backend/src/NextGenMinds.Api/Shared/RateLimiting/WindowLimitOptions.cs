using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Shared.RateLimiting;

/// <summary>"At most <see cref="PermitLimit"/> requests in each <see cref="WindowSeconds"/>-second window", counted per client address.</summary>
public sealed class WindowLimitOptions
{
    [Range(1, 1_000_000)]
    public int PermitLimit { get; init; } = 10;

    [Range(1, 3_600)]
    public int WindowSeconds { get; init; } = 60;
}
