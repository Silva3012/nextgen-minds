namespace NextGenMinds.Api.Modules.Missions;

/// <summary>
/// What other modules may read about the missions children have finished. Read-only. Limited to the signed-in family by
/// the tenant filter; Portfolio uses it for skill levels and badges and never queries <c>missions.*</c> itself.
/// </summary>
public interface IMissionHistory
{
    /// <summary>The finished missions and finished projects of one child. A child outside the signed-in family has none.</summary>
    Task<MissionHistory> GetForChildAsync(Guid childId, CancellationToken cancellationToken);

    /// <summary>The finished missions and finished projects of every child in the signed-in family.</summary>
    Task<MissionHistory> GetForFamilyAsync(CancellationToken cancellationToken);

    /// <summary>
    /// One mission of any assignment in the signed-in family, finished or not. Null when there is no such assignment in the
    /// family or its Quest has no mission with that key (or the Quest cannot be read).
    /// </summary>
    Task<MissionRecord?> FindAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken);
}
