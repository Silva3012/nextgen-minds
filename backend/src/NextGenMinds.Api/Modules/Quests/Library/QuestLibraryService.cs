using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Quests.Persistence;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;
using Npgsql;

namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>
/// A child is offered an approved Quest made for someone else, and may take their own Draft copy of it. No AI call happens
/// here, so there is no cost-cap check and no <c>AiCallLog</c> row. A copy counts toward the child's daily limit like any request.
/// </summary>
internal sealed partial class QuestLibraryService(
    AppDbContext db,
    ICurrentUser currentUser,
    QuestRequestValidator validator,
    QuestLibrary library,
    QuestParser parser,
    IQuestValidator questValidator,
    DailyRequestLimit dailyLimit,
    TimeProvider timeProvider,
    ILogger<QuestLibraryService> logger)
{
    /// <summary>
    /// The best library Quest for this request, or success with null when there is none. A request with "something you noticed"
    /// text never gets an offer: its Quest has to be made for this child alone.
    /// </summary>
    public async Task<Result<LibraryOffer?, QuestRequestFailure>> MatchAsync(CreateQuestRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<LibraryOffer?, QuestRequestFailure>.Failure(QuestRequestFailure.NoChild);
        }

        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            return Result<LibraryOffer?, QuestRequestFailure>.Failure(QuestRequestFailure.Invalid(validation));
        }

        if (!string.IsNullOrWhiteSpace(request.Noticed))
        {
            return Result<LibraryOffer?, QuestRequestFailure>.Success(null);
        }

        var criteria = new LibraryCriteria(childId, request.Interests ?? [], request.Sessions, request.MinutesPerSession);
        foreach (var candidate in await library.FindAsync(criteria, cancellationToken))
        {
            var parsed = parser.Parse(candidate.Content);
            if (!parsed.IsSuccess)
            {
                LogUnreadable(candidate.Id, candidate.SchemaVersion);
                continue;
            }

            return Result<LibraryOffer?, QuestRequestFailure>.Success(
                LibraryOfferMapper.ToOffer(candidate.Id, parsed.Value, candidate.PickedInterests, candidate.Sessions, candidate.MinutesPerSession));
        }

        return Result<LibraryOffer?, QuestRequestFailure>.Success(null);
    }

    /// <summary>
    /// Gives the child their own Draft copy. The match rules are checked again here, so an id alone is never trusted. The copy
    /// is checked with the Quest rules again too, in case they changed since it was made.
    /// </summary>
    public async Task<Result<Guid, QuestRequestFailure>> UseAsync(
        Guid libraryQuestId,
        UseLibraryQuestRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser is not { FamilyId: { } familyId, ChildId: { } childId })
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.NoChild);
        }

        var asked = new CreateQuestRequest(request.Interests, null, request.Sessions, request.MinutesPerSession);
        var validation = validator.Validate(asked);
        if (!validation.IsValid)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.Invalid(validation));
        }

        var now = timeProvider.GetUtcNow();
        switch (await dailyLimit.CheckAsync(familyId, childId, now, cancellationToken))
        {
            case DailyLimitStatus.ChildReached:
                return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.DailyLimit);
            case DailyLimitStatus.FamilyReached:
                return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.FamilyDailyLimit);
        }

        var criteria = new LibraryCriteria(childId, request.Interests ?? [], request.Sessions, request.MinutesPerSession, libraryQuestId);
        var candidates = await library.FindAsync(criteria, cancellationToken);
        var candidate = candidates.Count > 0 ? candidates[0] : null;
        if (candidate is null)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.LibraryQuestNotFound);
        }

        if (!questValidator.Validate(candidate.Content).IsSuccess)
        {
            LogInvalid(candidate.Id);
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.LibraryQuestInvalid);
        }

        var questId = Guid.NewGuid();
        var record = new QuestRequestRecord
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            ChildId = childId,
            Interests = [.. request.Interests ?? []],
            UsedFreeText = false,
            Sessions = request.Sessions,
            MinutesPerSession = request.MinutesPerSession,
            Status = QuestRequestStatus.Ready,
            QuestId = questId,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var copy = new StoredQuest
        {
            Id = questId,
            FamilyId = familyId,
            ChildId = childId,
            QuestRequestId = record.Id,
            Status = QuestStatus.Draft,
            AgeBand = candidate.AgeBand,
            Interests = [.. candidate.QuestInterests],
            SchemaVersion = candidate.SchemaVersion,
            Content = candidate.Content,
            CreatedAt = now,
            LibrarySourceQuestId = candidate.Id,
        };
        db.QuestRequests.Add(record);
        db.StoredQuests.Add(copy);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: QuestsModelConfiguration.LibraryCopyIndexName,
        })
        {
            // Two taps at once: the other copy won, so this child already has one and the match no longer holds.
            db.ChangeTracker.Clear();
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.LibraryQuestNotFound);
        }

        LogCopied(candidate.Id, questId);
        return Result<Guid, QuestRequestFailure>.Success(questId);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Library Quest {LibraryQuestId} copied as Quest {QuestId}")]
    private partial void LogCopied(Guid libraryQuestId, Guid questId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Library Quest {LibraryQuestId} no longer passes the Quest rules")]
    private partial void LogInvalid(Guid libraryQuestId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Library Quest {LibraryQuestId} (schema {SchemaVersion}) could not be read")]
    private partial void LogUnreadable(Guid libraryQuestId, int schemaVersion);
}
