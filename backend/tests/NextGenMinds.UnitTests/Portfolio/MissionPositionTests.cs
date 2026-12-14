using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Missions.Player;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class MissionPositionTests
{
    [Theory]
    [InlineData(true, MissionState.Now, true)]
    [InlineData(true, MissionState.Done, true)]
    [InlineData(true, MissionState.Next, false)]
    [InlineData(false, MissionState.Done, false)]
    [InlineData(false, MissionState.Now, false)]
    public void IsOpenForEvidence_ActiveAndState_OnlyNowAndDoneOfAnActiveProjectAreOpen(bool active, MissionState state, bool expected)
    {
        var position = new MissionPosition(Guid.NewGuid(), Guid.NewGuid(), active, state);

        Assert.Equal(expected, position.IsOpenForEvidence);
    }
}
