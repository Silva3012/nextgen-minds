using NextGenMinds.Api.Modules.Portfolio.Projects;
using NextGenMinds.Api.Modules.Portfolio.Storage;
using NextGenMinds.Api.Shared.Outcomes;
using QuestPDF.Fluent;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>
/// Makes the portfolio PDF inside the request: loads the data, applies the limits, downloads the chosen photos from storage
/// (a few at a time, async) and renders. Logs ids and counts only: never a link, a name or what a child wrote.
/// </summary>
public sealed partial class PortfolioPdfService(
    PortfolioLoader loader,
    IEvidenceStorage storage,
    TimeProvider timeProvider,
    ILogger<PortfolioPdfService> logger)
{
    private const int _parallelDownloads = 4;

    public async Task<Result<PortfolioFile, PortfolioFailure>> GetForCurrentChildAsync(CancellationToken cancellationToken) =>
        await MakeAsync(await loader.LoadForCurrentChildAsync(cancellationToken), cancellationToken);

    public async Task<Result<PortfolioFile, PortfolioFailure>> GetForChildAsync(Guid childId, CancellationToken cancellationToken) =>
        await MakeAsync(await loader.LoadForChildAsync(childId, cancellationToken), cancellationToken);

    private async Task<Result<PortfolioFile, PortfolioFailure>> MakeAsync(
        Result<PortfolioData, PortfolioFailure> loaded, CancellationToken cancellationToken)
    {
        if (!loaded.IsSuccess)
        {
            return Result<PortfolioFile, PortfolioFailure>.Failure(loaded.Error);
        }

        var data = loaded.Value;
        var selection = PortfolioPdfPlanner.Select(data.Projects, data.Evidence);
        var photos = await DownloadAsync(selection.Photos, cancellationToken);
        var madeOn = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        var model = PortfolioPdfModelBuilder.Build(data, selection, photos, madeOn);
        var bytes = new PortfolioPdf(model).GeneratePdf();
        LogMade(selection.Projects.Count, photos.Count, bytes.Length);
        return Result<PortfolioFile, PortfolioFailure>.Success(new PortfolioFile(bytes, PortfolioFileName.For(data.ChildName, madeOn)));
    }

    /// <summary>Downloads the photos a few at a time. A photo that is gone, too big, undecodable or over the memory budget is skipped.</summary>
    private async Task<Dictionary<Guid, byte[]>> DownloadAsync(IReadOnlyList<ReadyEvidence> photos, CancellationToken cancellationToken)
    {
        var downloaded = new Dictionary<Guid, byte[]>();
        long total = 0;
        using var gate = new SemaphoreSlim(_parallelDownloads);

        var tasks = photos.Select(async photo =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                if (Interlocked.Read(ref total) >= PortfolioPdfLimits.MaxTotalPhotoBytes)
                {
                    return;
                }

                var bytes = await storage.DownloadAsync(photo.BlobName, PortfolioPdfLimits.MaxPhotoBytes, cancellationToken);
                if (bytes is null || !PdfPhotos.CanDecode(bytes))
                {
                    LogPhotoSkipped(photo.Id);
                    return;
                }

                Interlocked.Add(ref total, bytes.Length);
                lock (downloaded)
                {
                    downloaded[photo.Id] = bytes;
                }
            }
            finally
            {
                gate.Release();
            }
        });
        await Task.WhenAll(tasks);
        return downloaded;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Portfolio PDF made: {Projects} projects, {Photos} photos, {Bytes} bytes")]
    private partial void LogMade(int projects, int photos, int bytes);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Evidence {EvidenceId} left out of the portfolio PDF: missing, too big or not a readable image")]
    private partial void LogPhotoSkipped(Guid evidenceId);
}
