using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Quests.Ratings;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>
/// The one place that reads Quests across families (D-025). It switches the tenant filter off on purpose, so every
/// predicate is written out below and the result type carries no family, child or request id.
/// </summary>
/// <remarks>
/// Why this is safe: only an Approved original made from picked interests alone (no free text) can match, so its
/// content was produced from interests, sessions, minutes and age band only and holds nothing about the family. A
/// parent has approved it. The caller gets the Quest content and the interest keys, never who made it.
/// The pooled star average (S4.4) is read the same way: it is one number per original Quest, grouped across families, and
/// no rating, comment or family reaches the caller.
/// </remarks>
internal sealed class QuestLibrary(AppDbContext db)
{
    /// <summary>The one age-band pool (D-026). Every Quest is generated and validated for "9-12" today.</summary>
    public const string AgeBand = "9-12";

    private const int _readAhead = 5;

    /// <summary>
    /// The best matches, most interests in common first, then the best average rating (a Quest nobody rated counts as
    /// <see cref="RatingRules.UnratedAverage"/>), then the newest approval. A Quest rated at or below
    /// <see cref="RatingRules.HiddenAtOrBelow"/> on average is never returned. A few are returned so the caller can skip
    /// one whose stored content can no longer be read.
    /// </summary>
    public async Task<IReadOnlyList<LibraryCandidate>> FindAsync(LibraryCriteria criteria, CancellationToken cancellationToken)
    {
        var picked = criteria.Interests.ToArray();

        // Cross-family on purpose, like the library itself: families rate their own copy, and the library pools every rating
        // of the original. It is a sub-select grouped by the original Quest, so the whole lookup stays one SQL query.
        var averages = db.QuestRatings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .GroupBy(r => r.RatedQuestId)
            .Select(g => new { QuestId = g.Key, Average = g.Average(r => (double)r.Stars) });

        var query = db.StoredQuests
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(q => q.Status == QuestStatus.Approved
                && q.LibrarySourceQuestId == null
                && q.AgeBand == AgeBand
                && q.ChildId != criteria.ChildId
                && !db.StoredQuests.IgnoreQueryFilters().Any(c => c.LibrarySourceQuestId == q.Id && c.ChildId == criteria.ChildId))
            .Join(
                db.QuestRequests.IgnoreQueryFilters(),
                q => q.QuestRequestId,
                r => r.Id,
                (q, r) => new { Quest = q, Request = r })
            .GroupJoin(averages, x => x.Quest.Id, a => a.QuestId, (x, a) => new { x.Quest, x.Request, Averages = a })
            .SelectMany(
                x => x.Averages.DefaultIfEmpty(),
                (x, a) => new { x.Quest, x.Request, Average = a == null ? (double?)null : a.Average })
            .Where(x => x.Average == null || x.Average > RatingRules.HiddenAtOrBelow)
            .Where(x => !x.Request.UsedFreeText
                && x.Request.Sessions == criteria.Sessions
                && x.Request.MinutesPerSession == criteria.MinutesPerSession
                && x.Request.Interests.Length > 0
                && x.Request.Interests.All(i => picked.Contains(i)));

        if (criteria.LibraryQuestId is { } id)
        {
            query = query.Where(x => x.Quest.Id == id);
        }

        return await query
            .OrderByDescending(x => x.Request.Interests.Length)
            .ThenByDescending(x => x.Average ?? RatingRules.UnratedAverage)
            .ThenByDescending(x => x.Quest.ApprovedAt ?? x.Quest.SentAt ?? x.Quest.CreatedAt)
            .ThenBy(x => x.Quest.Id)
            .Take(_readAhead)
            .Select(x => new LibraryCandidate(
                x.Quest.Id,
                x.Quest.AgeBand,
                x.Quest.Interests,
                x.Request.Interests,
                x.Quest.SchemaVersion,
                x.Quest.Content,
                x.Request.Sessions,
                x.Request.MinutesPerSession))
            .ToListAsync(cancellationToken);
    }
}
