using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>
/// A child's levels and badges, built from one snapshot per request. Every query is limited to the signed-in family by the
/// tenant filter and to one child here, so another family's child is simply not found.
/// </summary>
public sealed class ProgressService(
    AppDbContext db,
    ICurrentUser currentUser,
    IMissionHistory history,
    IFamilyChildren children,
    ProgressBuilder builder)
{
    /// <summary>The logged-in child's own progress.</summary>
    public async Task<Result<ProgressView, ProgressFailure>> GetForCurrentChildAsync(CancellationToken cancellationToken) =>
        currentUser.ChildId is { } childId
            ? Result<ProgressView, ProgressFailure>.Success(await BuildAsync(childId, cancellationToken))
            : Result<ProgressView, ProgressFailure>.Failure(ProgressFailure.NoChild);

    /// <summary>A parent looks at one of their children's progress. A child of another family is not found.</summary>
    public async Task<Result<ProgressView, ProgressFailure>> GetForChildAsync(Guid childId, CancellationToken cancellationToken)
    {
        var names = await children.GetNamesAsync([childId], cancellationToken);
        return names.ContainsKey(childId)
            ? Result<ProgressView, ProgressFailure>.Success(await BuildAsync(childId, cancellationToken))
            : Result<ProgressView, ProgressFailure>.Failure(ProgressFailure.ChildNotFound);
    }

    private async Task<ProgressView> BuildAsync(Guid childId, CancellationToken cancellationToken)
    {
        var finished = await history.GetForChildAsync(childId, cancellationToken);
        var confirmations = await db.MissionConfirmations
            .AsNoTracking()
            .Where(c => c.ChildId == childId)
            .ToListAsync(cancellationToken);
        var ready = await db.Evidence
            .AsNoTracking()
            .Where(e => e.ChildId == childId && e.Status == EvidenceStatus.Ready)
            .Select(e => new { e.AssignmentId, e.MissionKey })
            .Distinct()
            .ToListAsync(cancellationToken);

        var snapshot = new BadgeSnapshot(
            finished.Missions,
            finished.Assignments,
            ready.Select(e => (e.AssignmentId, e.MissionKey)).ToHashSet(),
            confirmations);
        return builder.Build(snapshot);
    }
}
