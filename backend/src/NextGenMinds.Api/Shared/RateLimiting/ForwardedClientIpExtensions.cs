using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Shared.RateLimiting;

public static class ForwardedClientIpExtensions
{
    /// <summary>Registers <see cref="ForwardedClientIpOptions"/> (checked at start) and the framework's forwarded-headers options.</summary>
    public static IServiceCollection AddForwardedClientIp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ForwardedClientIpOptions>()
            .Bind(configuration.GetSection(ForwardedClientIpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<ForwardedClientIpOptions>>((forwarded, proxy) =>
            {
                // Only the client address, not the scheme or host: nothing else here depends on them.
                forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
                forwarded.ForwardLimit = proxy.Value.ForwardLimit;

                // The framework trusts only loopback proxies by default. Our ingress has no fixed address, so the trust list is
                // emptied; that is safe only because the API is not reachable except through that ingress (see TrustForwardedFor).
                forwarded.KnownIPNetworks.Clear();
                forwarded.KnownProxies.Clear();
            });

        return services;
    }

    /// <summary>Reads the client address from <c>X-Forwarded-For</c> when <c>Proxy:TrustForwardedFor</c> is on. Must come first in the pipeline.</summary>
    public static IApplicationBuilder UseForwardedClientIp(this WebApplication app)
    {
        if (app.Services.GetRequiredService<IOptions<ForwardedClientIpOptions>>().Value.TrustForwardedFor)
        {
            app.UseForwardedHeaders();
        }

        return app;
    }
}
