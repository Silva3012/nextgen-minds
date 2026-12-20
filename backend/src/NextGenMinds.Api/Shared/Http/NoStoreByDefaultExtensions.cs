using Microsoft.Net.Http.Headers;

namespace NextGenMinds.Api.Shared.Http;

public static class NoStoreByDefaultExtensions
{
    private const string NoStore = "no-store";

    /// <summary>
    /// Every API response says <c>Cache-Control: no-store</c> unless its endpoint chose a header itself. Almost every answer
    /// holds one family's or one child's data, so no browser, proxy or back button may keep a copy (POPIA; shared family
    /// computers). An endpoint that is safe to cache opts in by setting its own header.
    /// </summary>
    public static IApplicationBuilder UseNoStoreByDefault(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                if (!context.Response.Headers.ContainsKey(HeaderNames.CacheControl))
                {
                    context.Response.Headers.CacheControl = NoStore;
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
}
