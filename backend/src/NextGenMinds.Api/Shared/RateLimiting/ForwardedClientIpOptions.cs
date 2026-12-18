namespace NextGenMinds.Api.Shared.RateLimiting;

/// <summary>
/// Whether to believe <c>X-Forwarded-For</c> when working out the client address that rate limits count by. Section <c>Proxy</c>.
/// Without it every request would seem to come from the ingress, and the whole pilot would share one limit.
/// </summary>
public sealed class ForwardedClientIpOptions
{
    public const string SectionName = "Proxy";

    /// <summary>
    /// Turn on only where the API is reachable through our own proxies and nowhere else (Container Apps with internal ingress:
    /// <c>infra/modules/apps.bicep</c>). Off for local runs and tests, where there is no proxy and the header would be a client's claim.
    /// </summary>
    public bool TrustForwardedFor { get; init; }
}
