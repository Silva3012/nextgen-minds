using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Quests.Persistence;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Persistence;
using Npgsql;

namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>
/// Stores the Quests in <c>backend/library-seed</c> as approved library originals owned by the system library family
/// (<see cref="ILibraryOwner"/>). Safe to run on every start: a file's Quest id is a hash of its content, so a Quest that is
/// already stored is left alone, and nothing of any real family is read or changed.
/// </summary>
/// <remarks>
/// Tenancy: seeded rows carry the owner family's id, which no signed-in family has, so the tenant filter hides them from everyone.
/// Only <see cref="QuestLibrary"/>, the deliberate cross-family read, ever returns them (to a child whose picks match). The existence
/// check below reads across families on purpose, so it is listed with the other filter bypasses.
/// </remarks>
internal sealed partial class QuestLibrarySeeder(
    AppDbContext db,
    ILibraryOwner owner,
    LibrarySeedChecker checker,
    IOptions<LibrarySeedOptions> options,
    TimeProvider timeProvider,
    ILogger<QuestLibrarySeeder> logger)
{
    public async Task<LibrarySeedResult> SeedAsync(CancellationToken cancellationToken)
    {
        var folder = Path.GetFullPath(options.Value.Path, AppContext.BaseDirectory);
        if (!Directory.Exists(folder))
        {
            LogNoFolder();
            return new LibrarySeedResult(0, 0, 0);
        }

        int added = 0, alreadyThere = 0, refused = 0;
        var seenIds = new HashSet<Guid>();
        var ownerReady = false;
        foreach (var path in Directory.EnumerateFiles(folder, "*.json").Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            var candidate = await ReadAsync(path, name, cancellationToken);
            if (candidate is null)
            {
                refused++;
                continue;
            }

            // Two files with the same Quest are one library entry.
            if (!seenIds.Add(candidate.QuestId) || await ExistsAsync(candidate.QuestId, cancellationToken))
            {
                alreadyThere++;
                continue;
            }

            if (!ownerReady)
            {
                await owner.EnsureExistsAsync(cancellationToken);
                ownerReady = true;
            }

            if (await AddAsync(candidate, cancellationToken))
            {
                LogAdded(name, candidate.QuestId);
                added++;
            }
            else
            {
                alreadyThere++;
            }
        }

        LogDone(added, alreadyThere, refused);
        return new LibrarySeedResult(added, alreadyThere, refused);
    }

    private async Task<SeedCandidate?> ReadAsync(string path, string name, CancellationToken cancellationToken)
    {
        string text;
        try
        {
            text = await File.ReadAllTextAsync(path, cancellationToken);
        }
        catch (IOException ex)
        {
            LogUnreadable(name, ex);
            return null;
        }

        var checkedFile = checker.Check(text);
        if (checkedFile.IsSuccess)
        {
            return checkedFile.Value;
        }

        // The reasons are about the Quest's text and the request facts, never about a family or a child.
        LogRefused(name, string.Join(" | ", checkedFile.Error));
        return null;
    }

    private Task<bool> ExistsAsync(Guid questId, CancellationToken cancellationToken) =>
        db.StoredQuests.IgnoreQueryFilters().AsNoTracking().AnyAsync(q => q.Id == questId, cancellationToken);

    /// <returns>False when another instance stored the same Quest between the check and the save.</returns>
    private async Task<bool> AddAsync(SeedCandidate candidate, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        db.QuestRequests.Add(new QuestRequestRecord
        {
            Id = candidate.RequestId,
            FamilyId = owner.FamilyId,
            ChildId = owner.ChildId,
            Interests = [.. candidate.Interests],
            UsedFreeText = false,
            Sessions = candidate.Sessions,
            MinutesPerSession = candidate.MinutesPerSession,
            Status = QuestRequestStatus.Ready,
            QuestId = candidate.QuestId,
            CreatedAt = now,
            UpdatedAt = now,
        });
        db.StoredQuests.Add(new StoredQuest
        {
            Id = candidate.QuestId,
            FamilyId = owner.FamilyId,
            ChildId = owner.ChildId,
            QuestRequestId = candidate.RequestId,
            Status = QuestStatus.Approved,
            AgeBand = candidate.Quest.AgeBand,
            Interests = [.. candidate.Quest.Interests],
            SchemaVersion = candidate.Quest.SchemaVersion,
            Content = candidate.Content,
            CreatedAt = now,
            SentAt = now,
            ApprovedAt = now,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "No library seed folder, so nothing to seed")]
    private partial void LogNoFolder();

    [LoggerMessage(Level = LogLevel.Information, Message = "Library seed file {FileName} stored as Quest {QuestId}")]
    private partial void LogAdded(string fileName, Guid questId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Library seed file {FileName} was refused and skipped: {Reasons}")]
    private partial void LogRefused(string fileName, string reasons);

    [LoggerMessage(Level = LogLevel.Error, Message = "Library seed file {FileName} could not be read and was skipped")]
    private partial void LogUnreadable(string fileName, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Library seed done: {Added} added, {AlreadyThere} already there, {Refused} refused")]
    private partial void LogDone(int added, int alreadyThere, int refused);
}
