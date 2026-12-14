namespace NextGenMinds.Api.Modules.Missions.Player;

/// <summary>Values of the <c>code</c> extension on a mission player 404 or 409. A client may recognise these; it never parses the messages.</summary>
public static class AssignmentErrorCodes
{
    public const string AssignmentNotFound = "assignment_not_found";
    public const string MissionNotFound = "mission_not_found";
    public const string MissionLocked = "mission_locked";
    public const string EvidenceRequired = "evidence_required";
}
