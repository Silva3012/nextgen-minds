namespace NextGenMinds.Api.Modules.Portfolio.Storage;

/// <summary>
/// When a read link expires. Times are rounded down to a five-minute window and the link lasts to the end of the next one,
/// so every link signed in the same window is the same URL and the browser can reuse the photo it already downloaded.
/// A link always has at least five minutes left (the frontend refreshes every four) and never more than ten.
/// </summary>
internal static class ReadLinkWindow
{
    public static readonly TimeSpan Size = TimeSpan.FromMinutes(5);

    /// <summary>How long the browser may keep a photo it read through a link. Private: no shared cache may store it.</summary>
    public const string CacheControl = "private, max-age=300";

    public static DateTimeOffset ExpiresAt(DateTimeOffset now)
    {
        var windowStart = now.AddTicks(-(now.UtcTicks % Size.Ticks));
        return windowStart + Size + Size;
    }
}
