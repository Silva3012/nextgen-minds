using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Modules.Portfolio.Storage;

/// <summary>
/// Blob Storage through <c>Azure.Storage.Blobs</c>. The SAS is signed with the account key from the connection string.
/// One <see cref="BlobServiceClient"/> for the process, as the SDK recommends. It never logs a link.
/// </summary>
public sealed class AzureEvidenceStorage : IEvidenceStorage, IDisposable
{
    private static readonly TimeSpan _linkLifetime = TimeSpan.FromMinutes(5);

    private readonly BlobServiceClient _service;
    private readonly BlobContainerClient _container;
    private readonly string[] _corsOrigins;
    private readonly SemaphoreSlim _prepareLock = new(1, 1);
    private bool _prepared;

    public AzureEvidenceStorage(IOptions<EvidenceStorageOptions> options)
    {
        var settings = options.Value;
        _service = new BlobServiceClient(settings.ConnectionString);
        _container = _service.GetBlobContainerClient(settings.ContainerName);
        _corsOrigins = settings.CorsOrigins;
    }

    public async Task<UploadGrant> CreateUploadUrlAsync(string blobName, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await PrepareAsync(cancellationToken);
        var expires = WholeSeconds(now + _linkLifetime); // a SAS holds whole seconds; report exactly what it says
        var sas = new BlobSasBuilder(BlobSasPermissions.Create, expires) // create only: a PUT cannot overwrite a blob that already exists
        {
            BlobContainerName = _container.Name,
            BlobName = blobName,
            Resource = "b",
        };
        return new UploadGrant(_container.GetBlobClient(blobName).GenerateSasUri(sas), expires);
    }

    public Uri CreateReadUrl(string blobName, DateTimeOffset now)
    {
        // Same window, same URL: see ReadLinkWindow. The cache header rides in the link (rscc), so stored blobs need no change.
        var sas = new BlobSasBuilder(BlobSasPermissions.Read, ReadLinkWindow.ExpiresAt(now))
        {
            BlobContainerName = _container.Name,
            BlobName = blobName,
            Resource = "b",
            CacheControl = ReadLinkWindow.CacheControl,
        };
        return _container.GetBlobClient(blobName).GenerateSasUri(sas);
    }

    public async Task<StoredBlob?> GetPropertiesAsync(string blobName, CancellationToken cancellationToken)
    {
        try
        {
            var properties = await _container.GetBlobClient(blobName).GetPropertiesAsync(cancellationToken: cancellationToken);
            return new StoredBlob(properties.Value.ContentLength, properties.Value.ContentType);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task<byte[]?> ReadStartAsync(string blobName, int count, CancellationToken cancellationToken)
    {
        try
        {
            var options = new BlobDownloadOptions { Range = new HttpRange(0, count) };
            var response = await _container.GetBlobClient(blobName).DownloadStreamingAsync(options, cancellationToken);
            await using var content = response.Value.Content;
            using var buffer = new MemoryStream(count);
            await content.CopyToAsync(buffer, cancellationToken);
            return buffer.ToArray();
        }
        catch (RequestFailedException ex) when (ex.Status is 404 or 416)
        {
            // 416: an empty blob has no first byte to range over. Either way there is nothing to read.
            return null;
        }
    }

    public async Task<byte[]?> DownloadAsync(string blobName, long maxBytes, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _container.GetBlobClient(blobName).DownloadStreamingAsync(cancellationToken: cancellationToken);
            await using var content = response.Value.Content;
            if (response.Value.Details.ContentLength > maxBytes)
            {
                return null;
            }

            using var buffer = new MemoryStream((int)response.Value.Details.ContentLength);
            await content.CopyToAsync(buffer, cancellationToken);
            return buffer.ToArray();
        }
        catch (RequestFailedException)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken) =>
        await _container.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);

    public async Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _container.GetBlobClient(blobName).DownloadStreamingAsync(cancellationToken: cancellationToken);
            return response.Value.Content;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task<int> DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken)
    {
        var deleted = 0;
        try
        {
            await foreach (var blob in _container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, cancellationToken))
            {
                if (await _container.GetBlobClient(blob.Name).DeleteIfExistsAsync(cancellationToken: cancellationToken))
                {
                    deleted++;
                }
            }
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // No container yet, so nothing was ever uploaded.
        }

        return deleted;
    }

    public void Dispose() => _prepareLock.Dispose();

    /// <summary>Creates the private container if it is missing, and (development only) the CORS rules the browser needs. Once per process.</summary>
    private async Task PrepareAsync(CancellationToken cancellationToken)
    {
        if (_prepared)
        {
            return;
        }

        await _prepareLock.WaitAsync(cancellationToken);
        try
        {
            if (_prepared)
            {
                return;
            }

            await _container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
            if (_corsOrigins.Length > 0)
            {
                var properties = (await _service.GetPropertiesAsync(cancellationToken)).Value;
                properties.Cors =
                [
                    new BlobCorsRule
                    {
                        AllowedOrigins = string.Join(',', _corsOrigins),
                        AllowedMethods = "PUT,GET,HEAD,OPTIONS",
                        AllowedHeaders = "content-type,x-ms-blob-type,x-ms-version",
                        ExposedHeaders = string.Empty,
                        MaxAgeInSeconds = 3600,
                    },
                ];
                await _service.SetPropertiesAsync(properties, cancellationToken);
            }

            _prepared = true;
        }
        finally
        {
            _prepareLock.Release();
        }
    }

    private static DateTimeOffset WholeSeconds(DateTimeOffset value) => value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
}
