using NextGenMinds.Api.Modules.Missions.Player;

namespace NextGenMinds.Api.Modules.Missions;

/// <summary>A mission of an assignment as seen from outside Missions.</summary>
/// <param name="AssignmentId">The assignment.</param>
/// <param name="ChildId">The child the assignment belongs to.</param>
/// <param name="AssignmentActive">False once every mission is finished.</param>
/// <param name="State">Done, Now or Next.</param>
public sealed record MissionPosition(Guid AssignmentId, Guid ChildId, bool AssignmentActive, MissionState State)
{
    /// <summary>The child may add evidence to the mission they are on, or to a finished one, while the project is Active.</summary>
    public bool IsOpenForEvidence => AssignmentActive && State is MissionState.Now or MissionState.Done;
}
