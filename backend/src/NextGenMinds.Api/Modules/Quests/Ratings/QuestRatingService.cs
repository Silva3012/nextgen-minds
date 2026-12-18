using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Modules.Quests.Persistence;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;
using Npgsql;

namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>
/// A parent rates the family's finished projects. Every query here is limited to the signed-in family by the tenant filter;
/// the pooled average the library reads is in <c>QuestLibrary</c>.
/// </summary>
public sealed partial class QuestRatingService(
    AppDbContext db,
    ICurrentUser currentUser,
    RatingValidator validator,
    IFinishedProjects finishedProjects,
    IQuestMissions questMissions,
    IFamilyChildren children,
    IUsageEvents usageEvents,
    TimeProvider timeProvider,
    ILogger<QuestRatingService> logger)
{
    private const string _unnamedChild = "Your child";

    /// <summary>The family's finished projects: unrated first, then newest finished first.</summary>
    public async Task<IReadOnlyList<RatableProject>> ListAsync(CancellationToken cancellationToken)
    {
        var finished = await finishedProjects.ListAsync(cancellationToken);
        if (finished.Count == 0)
        {
            return [];
        }

        var ratings = (await db.QuestRatings
                .AsNoTracking()
                .Select(r => new { r.QuestId, r.Stars, r.Comment })
                .ToListAsync(cancellationToken))
            .ToDictionary(r => r.QuestId);
        var names = await children.GetNamesAsync([.. finished.Select(f => f.ChildId).Distinct()], cancellationToken);

        var projects = new List<RatableProject>(finished.Count);
        foreach (var project in finished)
        {
            // A Quest whose stored content cannot be read is left out rather than breaking the list (logged by IQuestMissions).
            if (await questMissions.GetAsync(project.QuestId, cancellationToken) is not { } content)
            {
                continue;
            }

            ratings.TryGetValue(project.QuestId, out var rating);
            projects.Add(new RatableProject(
                project.QuestId,
                names.GetValueOrDefault(project.ChildId, _unnamedChild),
                content.Title,
                project.FinishedAt,
                rating?.Stars,
                rating?.Comment));
        }

        return [.. projects
            .OrderBy(p => p.Stars is not null)
            .ThenByDescending(p => p.FinishedAt)
            .ThenBy(p => p.QuestId)];
    }

    /// <summary>Saves the rating, or replaces this family's earlier one for the Quest.</summary>
    public async Task<Result<Guid, RatingFailure>> SaveAsync(Guid questId, SaveRatingRequest request, CancellationToken cancellationToken)
    {
        if (currentUser is not { FamilyId: { } familyId, AdultId: { } adultId })
        {
            return Result<Guid, RatingFailure>.Failure(RatingFailure.NotFound);
        }

        // Ownership first, so another family learns nothing from the field errors (404 before 400).
        var quest = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Id == questId)
            .Select(q => new { q.Id, q.LibrarySourceQuestId })
            .FirstOrDefaultAsync(cancellationToken);
        if (quest is null)
        {
            return Result<Guid, RatingFailure>.Failure(RatingFailure.NotFound);
        }

        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            return Result<Guid, RatingFailure>.Failure(RatingFailure.Invalid(validation));
        }

        if (await finishedProjects.FinishedAtAsync(questId, cancellationToken) is null)
        {
            return Result<Guid, RatingFailure>.Failure(RatingFailure.NotFinished);
        }

        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        var now = timeProvider.GetUtcNow();

        // Two saves at once: the unique (FamilyId, QuestId) index lets one insert win; the loser retries as an update.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var existing = await db.QuestRatings.FirstOrDefaultAsync(r => r.QuestId == questId, cancellationToken);
            var isFirstRating = existing is null;
            if (existing is null)
            {
                db.QuestRatings.Add(new QuestRating
                {
                    Id = Guid.NewGuid(),
                    FamilyId = familyId,
                    QuestId = questId,
                    RatedQuestId = quest.LibrarySourceQuestId ?? quest.Id,
                    Stars = request.Stars,
                    Comment = comment,
                    CreatedAt = now,
                    UpdatedAt = now,
                    RatedByUserId = adultId,
                });
            }
            else
            {
                existing.Stars = request.Stars;
                existing.Comment = comment;
                existing.UpdatedAt = now;
                existing.RatedByUserId = adultId;
            }

            try
            {
                if (isFirstRating)
                {
                    // Counted once: changing an earlier rating is not a new rating. Saved together with the rating.
                    await usageEvents.RecordAsync(UsageEventKind.QuestRated, familyId, null, questId, cancellationToken);
                }
                else
                {
                    await db.SaveChangesAsync(cancellationToken);
                }

                LogRated(questId, request.Stars);
                return Result<Guid, RatingFailure>.Success(questId);
            }
            catch (DbUpdateException ex) when (attempt == 0 && ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: QuestsModelConfiguration.RatingPerFamilyIndexName,
            })
            {
                db.ChangeTracker.Clear();
            }
        }

        // Not reachable: the second attempt either returns or lets its exception through. The compiler needs an ending.
        throw new InvalidOperationException("The rating could not be saved after a retry.");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest {QuestId} rated {Stars} stars")]
    private partial void LogRated(Guid questId, int stars);
}
