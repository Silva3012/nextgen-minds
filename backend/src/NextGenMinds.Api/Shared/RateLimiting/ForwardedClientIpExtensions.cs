using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Shared.RateLimiting;

public static class ForwardedClientIpExtensions
{
    private const string ForwardedForHeader = "X-Forwarded-For";

    /// <summary>Registers <see cref="ForwardedClientIpOptions"/> (checked at start).</summary>
    public static IServiceCollection AddForwardedClientIp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ForwardedClientIpOptions>()
            .Bind(configuration.GetSection(ForwardedClientIpOptions.SectionName))
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Sets the client address from <c>X-Forwarded-For</c> when <c>Proxy:TrustForwardedFor</c> is on (see <see cref="ClientIpResolver"/>:
    /// no hop count is needed). Must come first in the pipeline.
    /// </summary>
    public static IApplicationBuilder UseForwardedClientIp(this WebApplication app)
    {
        if (app.Services.GetRequiredService<IOptions<ForwardedClientIpOptions>>().Value.TrustForwardedFor)
        {
            app.Use((context, next) =>
            {
                context.Connection.RemoteIpAddress = ClientIpResolver.Resolve(
                    context.Request.Headers[ForwardedForHeader].ToString(),
                    context.Connection.RemoteIpAddress);
                return next(context);
            });
        }

        return app;
    }
}
