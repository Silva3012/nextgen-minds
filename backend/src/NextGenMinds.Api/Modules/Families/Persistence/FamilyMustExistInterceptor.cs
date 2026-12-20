using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.Persistence;

/// <summary>
/// The one guard that keeps a deleted family deleted (D-031, D-032). Most tenant tables hold a FamilyId with no foreign key to the
/// family, so a stale cookie (valid for up to a minute after the delete) could otherwise create rows nobody can export or erase.
/// Before any save that adds a tenant-owned row, this checks that the family is still there and throws
/// <see cref="FamilyNoLongerExistsException"/> if not. It covers every module and the worker, because they all save through the one DbContext.
/// It lives in Families because Families owns the Family table.
/// Cost: one primary-key lookup, only on saves that add rows (not on reads, updates or deletes), so no extra query on most requests.
/// Not covered: raw-SQL inserts (they all follow a read of a parent row that the delete removed), and a delete that commits in the few
/// milliseconds between this check and the insert (closing that fully needs a foreign key from every table to Families).
/// </summary>
public sealed class FamilyMustExistInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } context && FamiliesBeingUsed(context) is { Count: > 0 } ids)
        {
            var found = context.Set<Family>().AsNoTracking().Where(f => ids.Contains(f.Id)).Select(f => f.Id).ToList();
            ThrowIfMissing(ids, found);
        }

        return result;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context && FamiliesBeingUsed(context) is { Count: > 0 } ids)
        {
            var found = await context.Set<Family>().AsNoTracking().Where(f => ids.Contains(f.Id)).Select(f => f.Id).ToListAsync(cancellationToken);
            ThrowIfMissing(ids, found);
        }

        return result;
    }

    /// <summary>The families that new tenant-owned rows point to, minus any family created in the same save (sign-up).</summary>
    private static List<Guid> FamiliesBeingUsed(DbContext context)
    {
        var added = context.ChangeTracker.Entries().Where(entry => entry.State == EntityState.Added).ToList();
        var creating = added.Select(entry => entry.Entity).OfType<Family>().Select(family => family.Id).ToHashSet();
        return [.. added
            .Select(entry => entry.Entity)
            .OfType<ITenantOwned>()
            .Select(owned => owned.FamilyId)
            .Where(id => !creating.Contains(id))
            .Distinct()];
    }

    private static void ThrowIfMissing(List<Guid> wanted, List<Guid> found)
    {
        if (found.Count != wanted.Count)
        {
            throw new FamilyNoLongerExistsException();
        }
    }
}
