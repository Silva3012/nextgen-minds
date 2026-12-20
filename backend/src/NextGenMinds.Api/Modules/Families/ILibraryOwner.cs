namespace NextGenMinds.Api.Modules.Families;

/// <summary>
/// The system "library" family that owns the seeded Quests (S5.3). It is a family with no adult and no child row, so nobody can sign
/// in as it (sign-in needs an adult; a child session needs a child). The id is fixed, so every start finds the same owner, and
/// it is never handed out by sign-up (which generates new ids). Other modules ask for it here and never touch the Families tables.
/// </summary>
public interface ILibraryOwner
{
    /// <summary>The family id on every seeded row. No signed-in family ever has it, so the tenant filter hides those rows from everyone.</summary>
    Guid FamilyId { get; }

    /// <summary>The child id on seeded rows. There is no child row for it, so it never matches a child asking the library.</summary>
    Guid ChildId { get; }

    /// <summary>Creates the owner family row if it is not there yet. The save guard (D-032) needs it before any row can be added for it.</summary>
    Task EnsureExistsAsync(CancellationToken cancellationToken);
}
