using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>The limits from D-028. One place, so the upload check, the confirm check and the tests agree.</summary>
public static class EvidenceRules
{
    public const long MaxPhotoBytes = 2 * 1024 * 1024;
    public const long MaxAudioBytes = 3 * 1024 * 1024;
    public const int MaxPhotosPerMission = 3;
    public const int MaxAudioPerMission = 2;

    /// <summary>A pending upload older than this is ignored when counting (its link ran out ten minutes earlier).</summary>
    public static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(15);

    /// <summary>Only JPEG photos: the browser re-encodes every photo, which also drops the location data.</summary>
    public const string PhotoContentType = "image/jpeg";

    private static readonly string[] _audioContentTypes = ["audio/webm", "audio/mp4", "audio/ogg"];

    public static long MaxBytes(EvidenceKind kind) => kind == EvidenceKind.Photo ? MaxPhotoBytes : MaxAudioBytes;

    public static int MaxPerMission(EvidenceKind kind) => kind == EvidenceKind.Photo ? MaxPhotosPerMission : MaxAudioPerMission;

    public static bool IsAllowedContentType(EvidenceKind kind, string contentType) =>
        kind == EvidenceKind.Photo
            ? string.Equals(contentType, PhotoContentType, StringComparison.Ordinal)
            : _audioContentTypes.Contains(contentType, StringComparer.Ordinal);

    /// <summary>Lower-case media type without parameters ("Audio/WebM;codecs=opus" becomes "audio/webm").</summary>
    public static string NormaliseContentType(string contentType)
    {
        var semicolon = contentType.IndexOf(';', StringComparison.Ordinal);
        return (semicolon < 0 ? contentType : contentType[..semicolon]).Trim().ToLowerInvariant();
    }

    public static string BlobNameFor(Guid familyId, Guid assignmentId, Guid evidenceId) =>
        $"{familyId:D}/{assignmentId:D}/{evidenceId:D}";
}
