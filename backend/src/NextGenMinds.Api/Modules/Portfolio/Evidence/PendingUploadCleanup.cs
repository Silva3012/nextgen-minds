using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Storage;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// One sweep of abandoned uploads: Pending evidence older than <see cref="UploadCleanupOptions.MaxPendingAgeMinutes"/> loses
/// its file (if it was ever uploaded) and then its row. It runs with no signed-in family, so it reads every family's rows with
/// the tenant filter off (IgnoreQueryFilters), like the Quest worker; it only ever deletes, and only stale Pending rows.
/// Logs counts only.
/// </summary>
public sealed partial class PendingUploadCleanup(
    AppDbContext db,
    IEvidenceStorage storage,
    IOptions<UploadCleanupOptions> options,
    TimeProvider timeProvider,
    ILogger<PendingUploadCleanup> logger)
{
    /// <summary>Sweeps once and returns how many uploads were removed.</summary>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var staleBefore = settings.StaleBefore(timeProvider.GetUtcNow());
        var removed = 0;

        while (true)
        {
            var batch = await db.Evidence
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(e => e.Status == EvidenceStatus.Pending && e.CreatedAt < staleBefore)
                .OrderBy(e => e.CreatedAt)
                .Select(e => e.Id)
                .Take(settings.BatchSize)
                .ToListAsync(cancellationToken);

            var removedInBatch = 0;
            foreach (var id in batch)
            {
                if (await RemoveAsync(id, staleBefore, cancellationToken))
                {
                    removedInBatch++;
                }
            }

            removed += removedInBatch;

            // A full batch with progress may mean more is waiting. A batch that removed nothing (every row taken by another
            // instance, or already confirmed) must not make this loop spin.
            if (batch.Count < settings.BatchSize || removedInBatch == 0)
            {
                break;
            }
        }

        LogSwept(removed);
        return removed;
    }

    /// <summary>
    /// Deletes the row and, before the transaction commits, its file. The delete is conditional (still Pending, still stale) and
    /// holds the row's lock, so: a confirm that races it waits and then finds nothing; a second instance sweeping at once waits,
    /// finds the row gone and removes nothing; a storage failure rolls the row back, so the next sweep tries again.
    /// </summary>
    private async Task<bool> RemoveAsync(Guid evidenceId, DateTimeOffset staleBefore, CancellationToken cancellationToken)
    {
        var pending = nameof(EvidenceStatus.Pending);

        // A user-started transaction is safe only while no retrying execution strategy (EnableRetryOnFailure) is set.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var blobNames = await db.Database
            .SqlQuery<string>(
                $"""
                DELETE FROM portfolio."Evidence"
                WHERE "Id" = {evidenceId} AND "Status" = {pending} AND "CreatedAt" < {staleBefore}
                RETURNING "BlobName" AS "Value"
                """)
            .ToListAsync(cancellationToken);
        if (blobNames.Count == 0)
        {
            return false;
        }

        // Succeeds when the file was never uploaded (the child asked for a link and never used it).
        await storage.DeleteAsync(blobNames[0], cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Upload sweep removed {Count} abandoned uploads")]
    private partial void LogSwept(int count);
}
