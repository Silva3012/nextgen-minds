using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// The child's daily Quest limit. Every way of getting a Quest (a new request, or a copy from the library) counts the
/// same requests against the same limit.
/// </summary>
public sealed class DailyRequestLimit(AppDbContext db, IOptions<QuestLimitsOptions> limits)
{
    /// <summary>True when the child has already used all their requests for the UTC day <paramref name="now"/> falls in.</summary>
    public async Task<bool> IsReachedAsync(Guid childId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var today = QuestLimitWindows.DayStart(now);
        var askedToday = await db.QuestRequests
            .AsNoTracking()
            .CountAsync(r => r.ChildId == childId && r.CreatedAt >= today, cancellationToken);
        return askedToday >= limits.Value.RequestsPerChildPerDay;
    }
}
