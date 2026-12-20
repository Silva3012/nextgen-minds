namespace NextGenMinds.Api.Modules.Portfolio.Storage;

/// <summary>Where evidence files live. The API only signs links and checks files: bytes never pass through it.</summary>
public interface IEvidenceStorage
{
    /// <summary>A link the browser may PUT one blob to: create and write only, valid for five minutes.</summary>
    Task<UploadGrant> CreateUploadUrlAsync(string blobName, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>A link that reads one blob: read only, valid for five to ten minutes, the same URL within one five-minute window.</summary>
    Uri CreateReadUrl(string blobName, DateTimeOffset now);

    /// <summary>The real size and type of a stored blob, or null when there is no such blob.</summary>
    Task<StoredBlob?> GetPropertiesAsync(string blobName, CancellationToken cancellationToken);

    /// <summary>
    /// The first <paramref name="count"/> bytes of a blob (fewer when it is shorter), read with a ranged request so a large file
    /// is never downloaded. Null when there is no such blob.
    /// </summary>
    Task<byte[]?> ReadStartAsync(string blobName, int count, CancellationToken cancellationToken);

    /// <summary>
    /// Reads a whole blob into memory, for work the API does itself (the portfolio PDF). Null when there is no such blob or it
    /// is larger than <paramref name="maxBytes"/> (checked before any bytes are read), or when storage refuses the read: the
    /// PDF skips that photo rather than failing as a whole.
    /// </summary>
    Task<byte[]?> DownloadAsync(string blobName, long maxBytes, CancellationToken cancellationToken);

    /// <summary>Deletes a blob. Succeeds when it is already gone.</summary>
    Task DeleteAsync(string blobName, CancellationToken cancellationToken);

    /// <summary>
    /// A stream that reads a whole blob as it is pulled (nothing is buffered), for copying into a response. Null when there is no
    /// such blob. The caller disposes the stream.
    /// </summary>
    Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes every blob whose name starts with <paramref name="prefix"/> and returns how many it deleted. Safe to run again: blobs
    /// that are already gone are skipped, and a container that does not exist holds none.
    /// </summary>
    Task<int> DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken);
}
