using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.UnitTests.Quests.Review;

public sealed class QuestTransitionsTests
{
    [Theory]
    [InlineData(QuestStatus.AwaitingApproval)]
    [InlineData(QuestStatus.Replaced)]
    public void CanMove_FromDraftToSentOrReplaced_IsAllowed(QuestStatus to) =>
        Assert.True(QuestTransitions.CanMove(QuestStatus.Draft, to));

    [Theory]
    [InlineData(QuestStatus.AwaitingApproval, QuestStatus.AwaitingApproval)]
    [InlineData(QuestStatus.AwaitingApproval, QuestStatus.Replaced)]
    [InlineData(QuestStatus.Replaced, QuestStatus.AwaitingApproval)]
    [InlineData(QuestStatus.Replaced, QuestStatus.Replaced)]
    public void CanMove_FromAnythingButDraft_IsRefused(QuestStatus from, QuestStatus to) =>
        Assert.False(QuestTransitions.CanMove(from, to));

    [Fact]
    public void CanMove_DraftToDraft_IsRefused() =>
        Assert.False(QuestTransitions.CanMove(QuestStatus.Draft, QuestStatus.Draft));
}
