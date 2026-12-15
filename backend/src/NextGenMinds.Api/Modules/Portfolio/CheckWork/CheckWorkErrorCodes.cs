namespace NextGenMinds.Api.Modules.Portfolio.CheckWork;

/// <summary>Values of the <c>code</c> extension on a Check work 404 or 409. A client may recognise these; it never parses the messages.</summary>
public static class CheckWorkErrorCodes
{
    public const string MissionNotFound = "mission_not_found";
    public const string MissionNotFinished = "mission_not_finished";
    public const string NotAPillarMission = "not_a_pillar_mission";
}
