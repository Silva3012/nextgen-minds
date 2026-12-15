namespace NextGenMinds.Api.Modules.Portfolio.CheckWork;

public enum ConfirmFailure
{
    /// <summary>No adult is signed in.</summary>
    NoAdult,

    /// <summary>No such mission in this family.</summary>
    MissionNotFound,

    /// <summary>The mission is not finished, or has no confirmed photo or voice note.</summary>
    MissionNotFinished,

    /// <summary>The Show mission does not count toward a pillar level.</summary>
    NotAPillarMission,
}
