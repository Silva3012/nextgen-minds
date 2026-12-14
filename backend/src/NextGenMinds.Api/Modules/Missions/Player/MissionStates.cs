namespace NextGenMinds.Api.Modules.Missions.Player;

/// <summary>The done / now / next rule. Missions are done in order, so exactly the first unfinished one is "now".</summary>
public static class MissionStates
{
    /// <summary>
    /// States for missions already in Quest order. A finished mission is Done, the first unfinished one is Now and the
    /// rest are Next. When every mission is finished there is no Now.
    /// </summary>
    public static IReadOnlyList<MissionState> Compute(IReadOnlyList<string> orderedKeys, IReadOnlySet<string> finishedKeys)
    {
        var states = new List<MissionState>(orderedKeys.Count);
        var nowTaken = false;
        foreach (var key in orderedKeys)
        {
            if (finishedKeys.Contains(key))
            {
                states.Add(MissionState.Done);
            }
            else if (!nowTaken)
            {
                states.Add(MissionState.Now);
                nowTaken = true;
            }
            else
            {
                states.Add(MissionState.Next);
            }
        }

        return states;
    }
}
