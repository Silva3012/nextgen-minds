using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Families;

public sealed class FamilyChildren(AppDbContext db) : IFamilyChildren
{
    public async Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(
        IReadOnlyCollection<Guid> childIds,
        CancellationToken cancellationToken) =>
        // The tenant filter limits this to the signed-in family.
        await db.Children
            .AsNoTracking()
            .Where(c => childIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.DisplayName, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> ListNamesAsync(CancellationToken cancellationToken) =>
        await db.Children
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.DisplayName, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, FamilyChild>> GetProfilesAsync(
        IReadOnlyCollection<Guid> childIds,
        CancellationToken cancellationToken) =>
        await db.Children
            .AsNoTracking()
            .Where(c => childIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => new FamilyChild(c.DisplayName, c.Avatar), cancellationToken);
}
