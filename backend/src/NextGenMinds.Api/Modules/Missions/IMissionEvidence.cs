namespace NextGenMinds.Api.Modules.Missions;

/// <summary>
/// The Finish rule for evidence. Missions owns this abstraction and the Portfolio module implements it, so Missions never
/// references Portfolio (Portfolio already depends on Missions to ask whether a mission is open; the arrow stays one way).
/// </summary>
public interface IMissionEvidence
{
    /// <summary>True when the mission of this assignment has at least one confirmed photo or voice note.</summary>
    Task<bool> HasEvidenceAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken);
}
