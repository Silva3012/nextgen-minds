namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>The bounds that keep one PDF request small, in one place.</summary>
public static class PortfolioPdfLimits
{
    public const int MaxProjects = 20;
    public const int MaxPhotos = 60;
    public const int MaxPhotosPerMission = 3;

    /// <summary>A photo bigger than this is skipped (D-028 already limits uploads to 2 MB).</summary>
    public const long MaxPhotoBytes = 2 * 1024 * 1024;

    /// <summary>Stop downloading once this many photo bytes are in memory. The PDF re-encodes them far smaller.</summary>
    public const long MaxTotalPhotoBytes = 40L * 1024 * 1024;

    public const string OlderProjectsNote = "Older projects are not included.";
    public const string PhotosNote = "Some photos are not included.";
}
