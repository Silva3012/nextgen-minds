namespace NextGenMinds.Api.Shared.Privacy;

/// <summary>
/// What one module removes when a family is deleted (D-031): every row of its own tables that belongs to the family. The
/// coordinator calls every eraser inside ONE database transaction, in <see cref="Order"/>, so a failure leaves all rows in place.
/// Implementations name the family id in every query (the tenant filter is switched off on purpose) and are idempotent:
/// running again after the rows are gone deletes nothing and succeeds.
/// </summary>
public interface IFamilyDataEraser
{
    /// <summary>Where this module runs among the others; lower runs first. See <see cref="FamilyDataOrder"/>.</summary>
    int Order { get; }

    /// <summary>Deletes the family's rows from this module's tables and returns how many rows it deleted.</summary>
    Task<int> DeleteRowsAsync(Guid familyId, CancellationToken cancellationToken);
}
