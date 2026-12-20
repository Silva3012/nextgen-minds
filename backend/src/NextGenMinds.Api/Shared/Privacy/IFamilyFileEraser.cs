namespace NextGenMinds.Api.Shared.Privacy;

/// <summary>
/// A module that keeps files outside the database (Portfolio: evidence blobs). The coordinator deletes every file BEFORE it
/// deletes any row, so a failed run never leaves rows that point at files already gone and a second run can finish the job.
/// Implementations are idempotent: files that are already gone are not an error.
/// </summary>
public interface IFamilyFileEraser
{
    /// <summary>Deletes every file the family owns and returns how many it deleted.</summary>
    Task<int> DeleteFilesAsync(Guid familyId, CancellationToken cancellationToken);
}
