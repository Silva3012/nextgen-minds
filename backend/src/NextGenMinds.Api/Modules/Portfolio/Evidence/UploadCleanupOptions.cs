using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>When abandoned uploads are swept away (D-030). Section <c>UploadCleanup</c>.</summary>
public sealed class UploadCleanupOptions
{
    public const string SectionName = "UploadCleanup";

    /// <summary>How often the sweeper looks, in minutes. The first look is one interval after the app starts.</summary>
    [Range(1, 1_440)]
    public int IntervalMinutes { get; init; } = 60;

    /// <summary>A Pending upload older than this is abandoned: its link ran out 55 minutes earlier by default.</summary>
    [Range(1, 10_080)]
    public int MaxPendingAgeMinutes { get; init; } = 60;

    /// <summary>Most uploads handled before the sweeper looks again; a longer backlog is cleared over a few passes in one run.</summary>
    [Range(1, 1_000)]
    public int BatchSize { get; init; } = 100;

    /// <summary>Uploads created before this moment are stale when the sweeper runs at <paramref name="now"/>.</summary>
    public DateTimeOffset StaleBefore(DateTimeOffset now) => now - TimeSpan.FromMinutes(MaxPendingAgeMinutes);
}
