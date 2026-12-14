using NextGenMinds.Api.Modules.Missions.Player;

namespace NextGenMinds.UnitTests.Missions;

public sealed class MissionStatesTests
{
    private static readonly string[] _keys = ["m1", "m2", "m3", "m4"];

    [Fact]
    public void Compute_NothingFinished_FirstIsNowRestAreNext()
    {
        var states = MissionStates.Compute(_keys, new HashSet<string>());

        Assert.Equal([MissionState.Now, MissionState.Next, MissionState.Next, MissionState.Next], states);
    }

    [Fact]
    public void Compute_SomeFinished_FinishedAreDoneAndTheNextOneIsNow()
    {
        var states = MissionStates.Compute(_keys, new HashSet<string> { "m1", "m2" });

        Assert.Equal([MissionState.Done, MissionState.Done, MissionState.Now, MissionState.Next], states);
    }

    [Fact]
    public void Compute_AllFinished_EverythingIsDoneAndThereIsNoNow()
    {
        var states = MissionStates.Compute(_keys, new HashSet<string>(_keys));

        Assert.All(states, s => Assert.Equal(MissionState.Done, s));
    }

    [Fact]
    public void Compute_GapInFinishedKeys_OnlyTheFirstUnfinishedIsNow()
    {
        var states = MissionStates.Compute(_keys, new HashSet<string> { "m1", "m3" });

        Assert.Equal([MissionState.Done, MissionState.Now, MissionState.Done, MissionState.Next], states);
    }

    [Fact]
    public void Compute_UnknownFinishedKey_IsIgnored()
    {
        var states = MissionStates.Compute(_keys, new HashSet<string> { "gone" });

        Assert.Equal(MissionState.Now, states[0]);
        Assert.Equal(_keys.Length, states.Count);
    }

    [Fact]
    public void Compute_NoMissions_ReturnsNothing()
    {
        Assert.Empty(MissionStates.Compute([], new HashSet<string>()));
    }
}
