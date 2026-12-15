using NextGenMinds.Api.Modules.Portfolio.Storage;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>The portfolio page: a child's levels, badges and projects with cover photos. Cover links read for five minutes.</summary>
public sealed class PortfolioService(PortfolioLoader loader, IEvidenceStorage storage, TimeProvider timeProvider)
{
    public async Task<Result<PortfolioView, PortfolioFailure>> GetForCurrentChildAsync(CancellationToken cancellationToken) =>
        Map(await loader.LoadForCurrentChildAsync(cancellationToken));

    private Result<PortfolioView, PortfolioFailure> Map(Result<PortfolioData, PortfolioFailure> loaded)
    {
        if (!loaded.IsSuccess)
        {
            return Result<PortfolioView, PortfolioFailure>.Failure(loaded.Error);
        }

        var now = timeProvider.GetUtcNow();
        return Result<PortfolioView, PortfolioFailure>.Success(
            PortfolioViewBuilder.Build(loaded.Value, blobName => storage.CreateReadUrl(blobName, now).AbsoluteUri));
    }
}
