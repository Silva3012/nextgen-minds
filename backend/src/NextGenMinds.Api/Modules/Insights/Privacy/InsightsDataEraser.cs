using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Insights.Privacy;

/// <summary>
/// The Insights module's part of delete (D-031): the family's usage events go. <c>AiCallLogs</c> stay: they hold tokens, cost,
/// model and outcome with no family, child or text, and keep the pilot's spend honest. Nothing here is exported: usage events
/// and AI call logs are not about the family's content, and D-031 leaves them out of the ZIP.
/// </summary>
public sealed class InsightsDataEraser(AppDbContext db) : IFamilyDataEraser
{
    public int Order => FamilyDataOrder.Insights;

    public async Task<int> DeleteRowsAsync(Guid familyId, CancellationToken cancellationToken) =>
        await db.UsageEvents.IgnoreQueryFilters().Where(e => e.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
}
