using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Persistence;
using Npgsql;

namespace NextGenMinds.Api.Modules.Families;

/// <inheritdoc />
public sealed class LibraryOwner(AppDbContext db, TimeProvider timeProvider) : ILibraryOwner
{
    /// <inheritdoc />
    public Guid FamilyId { get; } = new("5e1f0000-0000-4000-8000-000000000001");

    /// <inheritdoc />
    public Guid ChildId { get; } = new("5e1f0000-0000-4000-8000-000000000002");

    /// <inheritdoc />
    public async Task EnsureExistsAsync(CancellationToken cancellationToken)
    {
        if (await db.Families.AsNoTracking().AnyAsync(f => f.Id == FamilyId, cancellationToken))
        {
            return;
        }

        db.Families.Add(new Family { Id = FamilyId, CreatedAt = timeProvider.GetUtcNow() });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another instance created it a moment ago: that is what we wanted.
            db.ChangeTracker.Clear();
        }
    }
}
