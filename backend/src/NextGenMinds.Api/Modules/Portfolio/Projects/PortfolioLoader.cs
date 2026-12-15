using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>
/// Loads one child's portfolio data. Every query is limited to the signed-in family by the tenant filter and to one child here,
/// so another family's child is simply not found. Asks Missions and Families through their public interfaces.
/// </summary>
public sealed class PortfolioLoader(
    AppDbContext db,
    ICurrentUser currentUser,
    IMissionHistory history,
    IFamilyChildren children,
    ProgressService progress)
{
    /// <summary>The logged-in child's own portfolio.</summary>
    public async Task<Result<PortfolioData, PortfolioFailure>> LoadForCurrentChildAsync(CancellationToken cancellationToken) =>
        currentUser.ChildId is { } childId
            ? await LoadAsync(childId, cancellationToken)
            : Result<PortfolioData, PortfolioFailure>.Failure(PortfolioFailure.NoChild);

    /// <summary>A parent's child. A child of another family is not found.</summary>
    public Task<Result<PortfolioData, PortfolioFailure>> LoadForChildAsync(Guid childId, CancellationToken cancellationToken) =>
        LoadAsync(childId, cancellationToken);

    private async Task<Result<PortfolioData, PortfolioFailure>> LoadAsync(Guid childId, CancellationToken cancellationToken)
    {
        var names = await children.GetNamesAsync([childId], cancellationToken);
        if (!names.TryGetValue(childId, out var name))
        {
            return Result<PortfolioData, PortfolioFailure>.Failure(PortfolioFailure.ChildNotFound);
        }

        var levels = await progress.GetForChildAsync(childId, cancellationToken);
        if (!levels.IsSuccess)
        {
            return Result<PortfolioData, PortfolioFailure>.Failure(PortfolioFailure.ChildNotFound);
        }

        var projects = await history.GetProjectsForChildAsync(childId, cancellationToken);
        var assignmentIds = projects.Select(p => p.AssignmentId).ToList();
        var evidence = await db.Evidence
            .AsNoTracking()
            .Where(e => e.ChildId == childId && e.Status == EvidenceStatus.Ready)
            .Select(e => new ReadyEvidence(e.Id, e.AssignmentId, e.MissionKey, e.Kind, e.BlobName, e.CreatedAt))
            .ToListAsync(cancellationToken);
        var reflections = (await db.Reflections
                .AsNoTracking()
                .Where(r => assignmentIds.Contains(r.AssignmentId))
                .Select(r => new { r.AssignmentId, r.MissionKey, r.Text })
                .ToListAsync(cancellationToken))
            .ToDictionary(r => (r.AssignmentId, r.MissionKey), r => r.Text);

        return Result<PortfolioData, PortfolioFailure>.Success(new PortfolioData(name, levels.Value, projects, evidence, reflections));
    }
}
