namespace NextGenMinds.Api.Modules.Missions.Player;

public enum AssignmentFailure
{
    /// <summary>No child is logged in.</summary>
    NoChild,

    /// <summary>No such assignment for this child (another child's, another family's, or its Quest cannot be read).</summary>
    AssignmentNotFound,

    /// <summary>The Quest has no mission with that key.</summary>
    MissionNotFound,

    /// <summary>An earlier mission is not finished yet.</summary>
    MissionLocked,

    /// <summary>The mission has no confirmed photo or voice note yet.</summary>
    EvidenceRequired,
}
