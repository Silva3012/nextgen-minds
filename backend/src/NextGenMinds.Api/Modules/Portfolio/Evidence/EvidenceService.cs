using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Storage;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// A child adds, lists and removes the photos and voice notes of their missions. Every query is limited to the signed-in
/// family by the tenant filter and to the logged-in child here, so another child's evidence is simply not found.
/// Logs carry ids only: never a link, a file name or what the child wrote.
/// </summary>
public sealed partial class EvidenceService(
    AppDbContext db,
    ICurrentUser currentUser,
    IMissionLookup missions,
    IEvidenceStorage storage,
    EvidenceValidator validator,
    IUsageEvents usageEvents,
    TimeProvider timeProvider,
    ILogger<EvidenceService> logger)
{
    private const string BlobTypeHeader = "x-ms-blob-type";
    private const string ContentTypeHeader = "Content-Type";

    public async Task<Result<UploadUrlResponse, EvidenceFailure>> CreateUploadUrlAsync(UploadUrlRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.FamilyId is not { } familyId || currentUser.ChildId is not { } childId)
        {
            return Result<UploadUrlResponse, EvidenceFailure>.Failure(EvidenceFailure.NoChild);
        }

        var validation = validator.ValidateUpload(request);
        if (!validation.IsValid)
        {
            return Result<UploadUrlResponse, EvidenceFailure>.Failure(EvidenceFailure.Invalid(validation.Errors, validation.Codes));
        }

        var missionKey = request.MissionKey ?? string.Empty;
        var position = await missions.FindAsync(request.AssignmentId, missionKey, cancellationToken);
        if (position is null)
        {
            return Result<UploadUrlResponse, EvidenceFailure>.Failure(EvidenceFailure.MissionNotFound);
        }

        if (!position.IsOpenForEvidence)
        {
            return Result<UploadUrlResponse, EvidenceFailure>.Failure(EvidenceFailure.MissionNotOpen);
        }

        var now = timeProvider.GetUtcNow();
        var counted = await CountAsync(request.AssignmentId, missionKey, validation.Kind, now, excluding: null, cancellationToken);
        if (counted >= EvidenceRules.MaxPerMission(validation.Kind))
        {
            return Result<UploadUrlResponse, EvidenceFailure>.Failure(EvidenceFailure.LimitReached);
        }

        var evidenceId = Guid.NewGuid();
        var blobName = EvidenceRules.BlobNameFor(familyId, request.AssignmentId, evidenceId);

        db.Evidence.Add(new StoredEvidence
        {
            Id = evidenceId,
            FamilyId = familyId,
            ChildId = childId,
            AssignmentId = request.AssignmentId,
            MissionKey = missionKey,
            Kind = validation.Kind,
            ContentType = validation.ContentType,
            SizeBytes = request.SizeBytes,
            BlobName = blobName,
            Status = EvidenceStatus.Pending,
            CreatedAt = now,
        });
        await db.SaveChangesAsync(cancellationToken);
        LogUploadStarted(evidenceId, request.AssignmentId);

        // The link is issued only once the row is saved, so a link never exists for evidence we failed to record.
        var grant = await storage.CreateUploadUrlAsync(blobName, now, cancellationToken);

        return Result<UploadUrlResponse, EvidenceFailure>.Success(new UploadUrlResponse(
            evidenceId,
            grant.Url.AbsoluteUri,
            grant.ExpiresAt,
            new Dictionary<string, string>
            {
                [BlobTypeHeader] = "BlockBlob",
                [ContentTypeHeader] = validation.ContentType,
            }));
    }

    /// <summary>
    /// Checks what storage really holds. A missing file is refused and the child may upload again; a file that is too big or
    /// the wrong type is deleted together with its row. Confirming evidence that is already Ready succeeds (a double tap).
    /// </summary>
    public async Task<Result<EvidenceView, EvidenceFailure>> ConfirmAsync(Guid evidenceId, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.NoChild);
        }

        var evidence = await db.Evidence.AsNoTracking().FirstOrDefaultAsync(e => e.Id == evidenceId && e.ChildId == childId, cancellationToken);
        if (evidence is null)
        {
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.EvidenceNotFound);
        }

        var now = timeProvider.GetUtcNow();
        if (evidence.Status == EvidenceStatus.Ready)
        {
            return Result<EvidenceView, EvidenceFailure>.Success(ToView(evidence, now));
        }

        // The project may have finished (or the mission gone) since the link was issued.
        var position = await missions.FindAsync(evidence.AssignmentId, evidence.MissionKey, cancellationToken);
        if (position is null)
        {
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.EvidenceNotFound);
        }

        if (!position.AssignmentActive)
        {
            await DiscardAsync(evidence, cancellationToken);
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.MissionNotOpen);
        }

        var stored = await storage.GetPropertiesAsync(evidence.BlobName, cancellationToken);
        if (stored is null)
        {
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.UploadInvalid);
        }

        var wrong = stored.SizeBytes <= 0
            || stored.SizeBytes > EvidenceRules.MaxBytes(evidence.Kind)
            || !string.Equals(EvidenceRules.NormaliseContentType(stored.ContentType), evidence.ContentType, StringComparison.Ordinal);
        if (wrong)
        {
            await DiscardAsync(evidence, cancellationToken);
            LogUploadRefused(evidenceId);
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.UploadInvalid);
        }

        // The browser announced a type, but storage keeps whatever was sent: the first bytes must really be that kind of file.
        var head = await storage.ReadStartAsync(evidence.BlobName, EvidenceSignatures.HeadBytes, cancellationToken);
        if (head is null)
        {
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.UploadInvalid);
        }

        if (!EvidenceSignatures.Matches(evidence.ContentType, head))
        {
            await DiscardAsync(evidence, cancellationToken);
            LogUploadRefusedSignature(evidenceId);
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.UploadInvalid);
        }

        // Two upload links can be open at once, so the limit is checked again against what is really Ready.
        var ready = await CountAsync(evidence.AssignmentId, evidence.MissionKey, evidence.Kind, now, excluding: evidence.Id, cancellationToken, readyOnly: true);
        if (ready >= EvidenceRules.MaxPerMission(evidence.Kind))
        {
            await DiscardAsync(evidence, cancellationToken);
            LogUploadRefusedLimit(evidenceId);
            return Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.LimitReached);
        }

        // Conditional on Pending: a confirm that races a delete or another confirm never throws.
        // The status change and its usage event are one transaction, so the event exists exactly when the evidence became Ready.
        var size = stored.SizeBytes;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var updated = await db.Evidence
            .Where(e => e.Id == evidenceId && e.Status == EvidenceStatus.Pending)
            .ExecuteUpdateAsync(
                set => set.SetProperty(e => e.SizeBytes, size)
                    .SetProperty(e => e.Status, EvidenceStatus.Ready)
                    .SetProperty(e => e.ConfirmedAt, now),
                cancellationToken);
        if (updated == 1)
        {
            await usageEvents.RecordAsync(UsageEventKind.EvidenceAdded, evidence.FamilyId, childId, evidenceId, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        if (updated == 0)
        {
            var current = await db.Evidence.AsNoTracking().FirstOrDefaultAsync(e => e.Id == evidenceId && e.ChildId == childId, cancellationToken);
            return current is { Status: EvidenceStatus.Ready }
                ? Result<EvidenceView, EvidenceFailure>.Success(ToView(current, now))
                : Result<EvidenceView, EvidenceFailure>.Failure(EvidenceFailure.EvidenceNotFound);
        }

        LogConfirmed(evidenceId);
        var confirmed = await db.Evidence.AsNoTracking().FirstAsync(e => e.Id == evidenceId, cancellationToken);
        return Result<EvidenceView, EvidenceFailure>.Success(ToView(confirmed, now));
    }

    public async Task<Result<MissionEvidenceView, EvidenceFailure>> ListAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is null)
        {
            return Result<MissionEvidenceView, EvidenceFailure>.Failure(EvidenceFailure.NoChild);
        }

        if (await missions.FindAsync(assignmentId, missionKey, cancellationToken) is null)
        {
            return Result<MissionEvidenceView, EvidenceFailure>.Failure(EvidenceFailure.MissionNotFound);
        }

        var now = timeProvider.GetUtcNow();
        var rows = await db.Evidence
            .AsNoTracking()
            .Where(e => e.AssignmentId == assignmentId && e.MissionKey == missionKey && e.Status == EvidenceStatus.Ready)
            .OrderBy(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
        var reflection = await db.Reflections
            .AsNoTracking()
            .Where(r => r.AssignmentId == assignmentId && r.MissionKey == missionKey)
            .Select(r => r.Text)
            .FirstOrDefaultAsync(cancellationToken);

        return Result<MissionEvidenceView, EvidenceFailure>.Success(
            new MissionEvidenceView([.. rows.Select(e => ToView(e, now))], reflection));
    }

    /// <summary>
    /// Removes a photo or voice note. Allowed on any mission of an Active assignment. A finished mission must keep at least
    /// one confirmed item, because it was finished on the strength of its evidence (domain rule 2): removing the last one
    /// is refused with 409 <c>evidence_required</c>. The child can add a new one first, then remove the old one.
    /// </summary>
    public async Task<Result<bool, EvidenceFailure>> DeleteAsync(Guid evidenceId, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.NoChild);
        }

        var evidence = await db.Evidence.FirstOrDefaultAsync(e => e.Id == evidenceId && e.ChildId == childId, cancellationToken);
        if (evidence is null)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.EvidenceNotFound);
        }

        var position = await missions.FindAsync(evidence.AssignmentId, evidence.MissionKey, cancellationToken);
        if (position is null)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.EvidenceNotFound);
        }

        if (!position.AssignmentActive)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.MissionNotOpen);
        }

        if (evidence.Status == EvidenceStatus.Ready && position.State == Missions.Player.MissionState.Done)
        {
            var otherReady = await db.Evidence.AnyAsync(
                e => e.AssignmentId == evidence.AssignmentId
                    && e.MissionKey == evidence.MissionKey
                    && e.Status == EvidenceStatus.Ready
                    && e.Id != evidence.Id,
                cancellationToken);
            if (!otherReady)
            {
                return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.EvidenceRequired);
            }
        }

        await DiscardAsync(evidence, cancellationToken);
        LogDeleted(evidenceId);
        return Result<bool, EvidenceFailure>.Success(true);
    }

    /// <summary>Pending uploads count only while they are younger than 15 minutes; Ready ones always count.</summary>
    private async Task<int> CountAsync(
        Guid assignmentId,
        string missionKey,
        EvidenceKind kind,
        DateTimeOffset now,
        Guid? excluding,
        CancellationToken cancellationToken,
        bool readyOnly = false)
    {
        var stalePending = now - EvidenceRules.PendingLifetime;
        return await db.Evidence
            .AsNoTracking()
            .Where(e => e.AssignmentId == assignmentId && e.MissionKey == missionKey && e.Kind == kind && e.Id != excluding)
            .CountAsync(
                e => e.Status == EvidenceStatus.Ready || (!readyOnly && e.CreatedAt > stalePending),
                cancellationToken);
    }

    private async Task DiscardAsync(StoredEvidence evidence, CancellationToken cancellationToken)
    {
        // The file goes first: a row without a file is harmless, a file without a row is never cleaned up.
        await storage.DeleteAsync(evidence.BlobName, cancellationToken);
        await db.Evidence.Where(e => e.Id == evidence.Id).ExecuteDeleteAsync(cancellationToken);
    }

    private EvidenceView ToView(StoredEvidence evidence, DateTimeOffset now) =>
        new(evidence.Id, evidence.Kind, evidence.ContentType, storage.CreateReadUrl(evidence.BlobName, now).AbsoluteUri, evidence.CreatedAt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Evidence {EvidenceId} upload started on assignment {AssignmentId}")]
    private partial void LogUploadStarted(Guid evidenceId, Guid assignmentId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Evidence {EvidenceId} confirmed")]
    private partial void LogConfirmed(Guid evidenceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Evidence {EvidenceId} refused: the stored file is too big or the wrong type")]
    private partial void LogUploadRefused(Guid evidenceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Evidence {EvidenceId} refused: the first bytes of the stored file are not the type it was announced as")]
    private partial void LogUploadRefusedSignature(Guid evidenceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Evidence {EvidenceId} refused: the mission already has the most allowed")]
    private partial void LogUploadRefusedLimit(Guid evidenceId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Evidence {EvidenceId} deleted")]
    private partial void LogDeleted(Guid evidenceId);
}
