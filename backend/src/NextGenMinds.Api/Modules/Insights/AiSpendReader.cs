using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Insights;

public sealed class AiSpendReader(AppDbContext db) : IAiSpendReader
{
    public async Task<decimal> GetTotalCostUsdAsync(
        DateTimeOffset fromInclusive,
        DateTimeOffset toExclusive,
        CancellationToken cancellationToken) =>
        await db.AiCallLogs
            .AsNoTracking()
            .Where(log => log.CreatedAt >= fromInclusive && log.CreatedAt < toExclusive)
            .SumAsync(log => log.CostUsd, cancellationToken);
}
