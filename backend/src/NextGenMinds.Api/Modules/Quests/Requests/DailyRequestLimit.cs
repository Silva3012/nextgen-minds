using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// The daily Quest limits: per child (D-024) and per family (D-030), both per UTC day. Every way of getting a Quest (a new
/// request, a regeneration, or a copy from the library) counts the same requests against the same limits.
/// </summary>
public sealed class DailyRequestLimit(AppDbContext db, IOptions<QuestLimitsOptions> limits)
{
    /// <summary>Which limit, if any, is already used up for the UTC day <paramref name="now"/> falls in.</summary>
    public async Task<DailyLimitStatus> CheckAsync(Guid familyId, Guid childId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var today = QuestLimitWindows.DayStart(now);
        var familyToday = db.QuestRequests.AsNoTracking().Where(r => r.FamilyId == familyId && r.CreatedAt >= today);
        var familyCount = await familyToday.CountAsync(cancellationToken);
        var childCount = await familyToday.CountAsync(r => r.ChildId == childId, cancellationToken);
        return DailyLimitRule.Evaluate(childCount, familyCount, limits.Value.RequestsPerChildPerDay, limits.Value.RequestsPerFamilyPerDay);
    }
}
