using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Persistence;
using NextGenMinds.Api.Modules.Portfolio.Storage;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;
using Npgsql;

namespace NextGenMinds.Api.Modules.Portfolio.CheckWork;

/// <summary>
/// A parent looks at the evidence of finished missions and confirms them. Every query is limited to the signed-in family by
/// the tenant filter, so another family's mission is simply not found. Logs carry ids only: never a link or what a child wrote.
/// </summary>
public sealed partial class CheckWorkService(
    AppDbContext db,
    ICurrentUser currentUser,
    IMissionHistory history,
    IFamilyChildren children,
    IEvidenceStorage storage,
    TimeProvider timeProvider,
    ILogger<CheckWorkService> logger)
{
    public const int MaxItems = 50;

    private const string _unnamedChild = "Your child";

    /// <summary>Finished, unconfirmed pillar missions that have evidence, newest first, at most <see cref="MaxItems"/>.</summary>
    public async Task<IReadOnlyList<CheckWorkItem>> ListAsync(CancellationToken cancellationToken)
    {
        var waiting = await WaitingAsync(cancellationToken);
        var page = waiting.Take(MaxItems).ToList();
        if (page.Count == 0)
        {
            return [];
        }

        var assignmentIds = page.Select(m => m.AssignmentId).Distinct().ToList();
        var wanted = page.Select(m => (m.AssignmentId, m.MissionKey)).ToHashSet();
        var evidence = (await db.Evidence
                .AsNoTracking()
                .Where(e => assignmentIds.Contains(e.AssignmentId) && e.Status == EvidenceStatus.Ready)
                .OrderBy(e => e.CreatedAt)
                .ThenBy(e => e.Id)
                .ToListAsync(cancellationToken))
            .Where(e => wanted.Contains((e.AssignmentId, e.MissionKey)))
            .ToList();
        var reflections = (await db.Reflections
                .AsNoTracking()
                .Where(r => assignmentIds.Contains(r.AssignmentId))
                .Select(r => new { r.AssignmentId, r.MissionKey, r.Text })
                .ToListAsync(cancellationToken))
            .ToDictionary(r => (r.AssignmentId, r.MissionKey), r => r.Text);
        var profiles = await children.GetProfilesAsync([.. page.Select(m => m.ChildId).Distinct()], cancellationToken);

        var now = timeProvider.GetUtcNow();
        return [.. page.Select(m =>
        {
            var profile = profiles.GetValueOrDefault(m.ChildId);
            return new CheckWorkItem(
                m.ChildId,
                profile?.Name ?? _unnamedChild,
                profile?.Avatar ?? string.Empty,
                m.AssignmentId,
                m.MissionKey,
                m.QuestTitle,
                m.MissionTitle,
                m.Pillar,
                m.CompletedAt,
                reflections.GetValueOrDefault((m.AssignmentId, m.MissionKey)),
                [.. evidence
                    .Where(e => e.AssignmentId == m.AssignmentId && e.MissionKey == m.MissionKey)
                    .Select(e => new EvidenceView(e.Id, e.Kind, e.ContentType, storage.CreateReadUrl(e.BlobName, now).AbsoluteUri, e.CreatedAt))]);
        })];
    }

    public async Task<CheckWorkCount> CountAsync(CancellationToken cancellationToken) =>
        new((await WaitingAsync(cancellationToken)).Count);

    /// <summary>Confirms a finished pillar mission. Confirming one that is already confirmed succeeds without a second row.</summary>
    public async Task<Result<bool, ConfirmFailure>> ConfirmAsync(ConfirmMissionRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.AdultId is not { } adultId || currentUser.FamilyId is not { } familyId)
        {
            return Result<bool, ConfirmFailure>.Failure(ConfirmFailure.NoAdult);
        }

        var missionKey = request.MissionKey ?? string.Empty;
        var mission = missionKey.Length == 0 ? null : await history.FindAsync(request.AssignmentId, missionKey, cancellationToken);
        if (mission is null)
        {
            return Result<bool, ConfirmFailure>.Failure(ConfirmFailure.MissionNotFound);
        }

        if (mission.Pillar == Pillar.Show)
        {
            return Result<bool, ConfirmFailure>.Failure(ConfirmFailure.NotAPillarMission);
        }

        var hasEvidence = mission.CompletedAt is not null && await db.Evidence
            .AsNoTracking()
            .AnyAsync(e => e.AssignmentId == mission.AssignmentId && e.MissionKey == missionKey && e.Status == EvidenceStatus.Ready, cancellationToken);
        if (!hasEvidence)
        {
            return Result<bool, ConfirmFailure>.Failure(ConfirmFailure.MissionNotFinished);
        }

        if (await ExistsAsync(mission.AssignmentId, missionKey, cancellationToken))
        {
            return Result<bool, ConfirmFailure>.Success(true);
        }

        db.MissionConfirmations.Add(new MissionConfirmation
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            ChildId = mission.ChildId,
            AssignmentId = mission.AssignmentId,
            MissionKey = missionKey,
            Pillar = mission.Pillar,
            ConfirmedAt = timeProvider.GetUtcNow(),
            ConfirmedByUserId = adultId,
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: PortfolioModelConfiguration.ConfirmationIndexName,
        })
        {
            // A second tap may have won the race: the unique index kept one row, which is what the parent wanted.
            db.ChangeTracker.Clear();
            return Result<bool, ConfirmFailure>.Success(true);
        }

        LogConfirmed(mission.AssignmentId, mission.ChildId);
        return Result<bool, ConfirmFailure>.Success(true);
    }

    private Task<bool> ExistsAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken) =>
        db.MissionConfirmations.AsNoTracking().AnyAsync(c => c.AssignmentId == assignmentId && c.MissionKey == missionKey, cancellationToken);

    /// <summary>Every finished pillar mission of the family that has evidence and no confirmation, newest first.</summary>
    private async Task<List<FinishedMission>> WaitingAsync(CancellationToken cancellationToken)
    {
        var finished = await history.GetForFamilyAsync(cancellationToken);
        var candidates = finished.Missions.Where(m => m.Pillar != Pillar.Show).ToList();
        if (candidates.Count == 0)
        {
            return [];
        }

        var confirmed = (await db.MissionConfirmations
                .AsNoTracking()
                .Select(c => new { c.AssignmentId, c.MissionKey })
                .ToListAsync(cancellationToken))
            .Select(c => (c.AssignmentId, c.MissionKey))
            .ToHashSet();
        var ready = (await db.Evidence
                .AsNoTracking()
                .Where(e => e.Status == EvidenceStatus.Ready)
                .Select(e => new { e.AssignmentId, e.MissionKey })
                .Distinct()
                .ToListAsync(cancellationToken))
            .Select(e => (e.AssignmentId, e.MissionKey))
            .ToHashSet();

        return [.. candidates
            .Where(m => !confirmed.Contains((m.AssignmentId, m.MissionKey)) && ready.Contains((m.AssignmentId, m.MissionKey)))
            .OrderByDescending(m => m.CompletedAt)
            .ThenBy(m => m.AssignmentId)
            .ThenBy(m => m.MissionKey, StringComparer.Ordinal)];
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Mission confirmed on assignment {AssignmentId} for child {ChildId}")]
    private partial void LogConfirmed(Guid assignmentId, Guid childId);
}
