using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>How many sessions a Quest's missions need. Shared by <see cref="TimeRule"/> and the eval report.</summary>
public static class MissionPacking
{
    /// <summary>
    /// Packs the missions in order into sessions: a new session starts when the next mission would not fit
    /// in what is left of the current one.
    /// </summary>
    public static int SessionsNeeded(Quest quest)
    {
        var sessionsNeeded = 0;
        var usedInSession = 0;
        foreach (var mission in quest.Missions.OrderBy(m => m.Order))
        {
            if (sessionsNeeded == 0 || usedInSession + mission.Minutes > quest.MinutesPerSession)
            {
                sessionsNeeded++;
                usedInSession = 0;
            }

            usedInSession += mission.Minutes;
        }

        return sessionsNeeded;
    }
}
