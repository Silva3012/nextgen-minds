namespace NextGenMinds.Api.Modules.Missions;

/// <summary>What other modules may ask Missions about one mission of the logged-in child's assignment.</summary>
public interface IMissionLookup
{
    /// <summary>
    /// Where the mission is for the logged-in child. Null when there is no child, no such assignment for this child (another
    /// child's or another family's included) or the Quest has no mission with that key.
    /// </summary>
    Task<MissionPosition?> FindAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken);
}
