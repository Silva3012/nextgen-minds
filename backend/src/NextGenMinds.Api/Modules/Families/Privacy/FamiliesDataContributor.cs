using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>
/// The Families module's part of export and delete (D-031): the family, the adult (and their Identity rows) and the children.
/// The export lists the profile fields only: never the password hash, security stamp, PIN hash or PIN lock state.
/// </summary>
public sealed class FamiliesDataContributor(AppDbContext db) : IFamilyDataExporter, IFamilyDataEraser
{
    public int Order => FamilyDataOrder.Families;

    public async Task ExportAsync(Guid familyId, IFamilyExportWriter writer, CancellationToken cancellationToken)
    {
        var createdAt = await db.Families
            .AsNoTracking()
            .Where(f => f.Id == familyId)
            .Select(f => (DateTimeOffset?)f.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        writer.AddSection("family", new ExportedFamily(createdAt));

        var adults = await db.Users
            .AsNoTracking()
            .Where(a => a.FamilyId == familyId)
            .OrderBy(a => a.Id)
            .Select(a => new ExportedAdult(a.DisplayName, a.Email, a.ConsentGivenAt, a.ConsentVersion))
            .ToListAsync(cancellationToken);
        // One adult per family today (no invites); a list keeps the shape if that ever changes.
        writer.AddSection("adults", adults);

        var children = await db.Children
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.FamilyId == familyId)
            .Select(c => new ExportChild(c.Id, c.DisplayName, c.Avatar, c.AgeBand, c.CreatedAt))
            .ToListAsync(cancellationToken);
        foreach (var child in children)
        {
            writer.AddChild(child);
        }
    }

    public async Task<int> DeleteRowsAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var children = await db.Children
            .IgnoreQueryFilters()
            .Where(c => c.FamilyId == familyId)
            .ExecuteDeleteAsync(cancellationToken);

        // The Identity rows (claims, logins, tokens) go with the adult through their cascading foreign keys.
        var adults = await db.Users
            .Where(a => a.FamilyId == familyId)
            .ExecuteDeleteAsync(cancellationToken);

        var families = await db.Families
            .Where(f => f.Id == familyId)
            .ExecuteDeleteAsync(cancellationToken);

        return children + adults + families;
    }

    private sealed record ExportedFamily(DateTimeOffset? CreatedAt);

    private sealed record ExportedAdult(string DisplayName, string? Email, DateTimeOffset ConsentGivenAt, string ConsentVersion);
}
