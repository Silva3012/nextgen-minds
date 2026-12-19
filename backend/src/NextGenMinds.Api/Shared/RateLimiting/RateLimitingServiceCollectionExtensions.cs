using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Shared.RateLimiting;

public static class RateLimitingServiceCollectionExtensions
{
    private const string UnknownClient = "unknown";

    /// <summary>
    /// Registers the options (checked at start) and one fixed-window policy per limited route group, each partitioned by the
    /// client address. Needs <c>app.UseRateLimiter()</c> and <c>RequireRateLimiting</c> on the routes. Policies read the options
    /// when a request arrives, so a test host that changes the configuration changes the limits.
    /// </summary>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RateLimitOptions>()
            .Bind(configuration.GetSection(RateLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, cancellationToken) =>
            {
                var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait)
                    ? (int)Math.Ceiling(wait.TotalSeconds)
                    : 60;
                await TooManyRequests.Create(retryAfter).ExecuteAsync(context.HttpContext);
            };

            AddWindowPolicy(limiter, RateLimitPolicies.SignIn, o => o.SignIn);
            AddWindowPolicy(limiter, RateLimitPolicies.PinLogin, o => o.PinLogin);
            AddWindowPolicy(limiter, RateLimitPolicies.QuestRequests, o => o.QuestRequests);
            AddWindowPolicy(limiter, RateLimitPolicies.PdfDownloads, o => o.PdfDownloads);
            AddWindowPolicy(limiter, RateLimitPolicies.FamilyExports, o => o.FamilyExports);
        });

        return services;
    }

    private static void AddWindowPolicy(RateLimiterOptions limiter, string name, Func<RateLimitOptions, WindowLimitOptions> select) =>
        limiter.AddPolicy(name, httpContext =>
        {
            var options = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;
            var client = httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownClient;
            if (!options.Enabled)
            {
                return RateLimitPartition.GetNoLimiter(client);
            }

            var window = select(options);
            return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = window.PermitLimit,
                Window = TimeSpan.FromSeconds(window.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true,
            });
        });
}
