namespace NextGenMinds.Api.Modules.Missions;

/// <summary>Finished missions (any pillar, Show included) and finished projects. Missions of a Quest that cannot be read are left out.</summary>
public sealed record MissionHistory(IReadOnlyList<FinishedMission> Missions, IReadOnlyList<FinishedAssignment> Assignments)
{
    public static MissionHistory Empty { get; } = new([], []);
}
