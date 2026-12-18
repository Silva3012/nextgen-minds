using System.Globalization;

namespace NextGenMinds.Api.Shared.RateLimiting;

/// <summary>The one 429 every rate limit answers with: RFC 7807, <c>code: too_many_requests</c> and a <c>Retry-After</c> header.</summary>
public static class TooManyRequests
{
    public const string Code = "too_many_requests";

    /// <summary>Written for a child, because a child may see it.</summary>
    public const string Message = "Slow down a little and try again in a minute.";

    public static IResult Create(int retryAfterSeconds) => new Answer(Math.Max(1, retryAfterSeconds));

    private sealed class Answer(int retryAfterSeconds) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
            return Results.Problem(
                    statusCode: StatusCodes.Status429TooManyRequests,
                    title: Message,
                    extensions: new Dictionary<string, object?> { ["code"] = Code })
                .ExecuteAsync(httpContext);
        }
    }
}
