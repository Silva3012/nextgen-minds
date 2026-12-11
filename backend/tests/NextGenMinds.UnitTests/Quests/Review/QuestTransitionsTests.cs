using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.UnitTests.Quests.Review;

public sealed class QuestTransitionsTests
{
    [Theory]
    [InlineData(QuestStatus.Draft, QuestStatus.AwaitingApproval)]
    [InlineData(QuestStatus.Draft, QuestStatus.Replaced)]
    [InlineData(QuestStatus.AwaitingApproval, QuestStatus.Approved)]
    [InlineData(QuestStatus.AwaitingApproval, QuestStatus.Rejected)]
    public void CanMove_AllowedMoves_AreAllowed(QuestStatus from, QuestStatus to) =>
        Assert.True(QuestTransitions.CanMove(from, to));

    [Theory]
    [InlineData(QuestStatus.Draft, QuestStatus.Draft)]
    [InlineData(QuestStatus.Draft, QuestStatus.Approved)]
    [InlineData(QuestStatus.Draft, QuestStatus.Rejected)]
    [InlineData(QuestStatus.AwaitingApproval, QuestStatus.Draft)]
    [InlineData(QuestStatus.AwaitingApproval, QuestStatus.AwaitingApproval)]
    [InlineData(QuestStatus.AwaitingApproval, QuestStatus.Replaced)]
    public void CanMove_SkippingAStepOrGoingBack_IsRefused(QuestStatus from, QuestStatus to) =>
        Assert.False(QuestTransitions.CanMove(from, to));

    [Theory]
    [InlineData(QuestStatus.Approved)]
    [InlineData(QuestStatus.Rejected)]
    [InlineData(QuestStatus.Replaced)]
    public void CanMove_FromAFinalStatus_IsRefusedForEveryTarget(QuestStatus from)
    {
        foreach (var to in Enum.GetValues<QuestStatus>())
        {
            Assert.False(QuestTransitions.CanMove(from, to));
        }
    }
}
