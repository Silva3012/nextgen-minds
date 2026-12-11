using NextGenMinds.Api.Modules.Quests.Generation.Development;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Review;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.UnitTests.Quests.Review;

public sealed class QuestViewMapperTests
{
    private static Quest MakeQuest() =>
        DevelopmentQuestFactory.Create(new QuestDraftRequest(["Football", "how ants find sugar"], 6, 45, "9-12", "en", new Dictionary<string, string>(), null));

    [Fact]
    public void ToView_PickedKeys_ShowDisplayWordsAndNeverTheTypedText()
    {
        var view = QuestViewMapper.ToView(Guid.NewGuid(), QuestStatus.Draft, MakeQuest(), ["football", "space"], hasNoticedText: true);

        Assert.Equal(["Football", "Space"], view.Interests);
        Assert.True(view.HasNoticedText);
        Assert.DoesNotContain("ants", string.Join(' ', view.Interests), StringComparison.Ordinal);
    }

    [Fact]
    public void ToView_Missions_AreInOrderWithTheShowMissionLastAndNamedAsShow()
    {
        var view = QuestViewMapper.ToView(Guid.NewGuid(), QuestStatus.Draft, MakeQuest(), ["football"], hasNoticedText: false);

        Assert.Equal(view.Missions.OrderBy(m => m.Order).Select(m => m.Key), view.Missions.Select(m => m.Key));
        Assert.Equal(Pillar.Show, view.Missions[^1].Pillar);
        Assert.Equal(view.Missions[^1].Title, view.Show.Title);
    }

    [Fact]
    public void ToView_Materials_AreJustTheNames()
    {
        var quest = MakeQuest();

        var view = QuestViewMapper.ToView(Guid.NewGuid(), QuestStatus.AwaitingApproval, quest, ["football"], hasNoticedText: false);

        Assert.Equal(quest.Materials.Select(m => m.Item), view.Materials);
        Assert.Equal(quest.EstimatedTotalCostZar, view.EstimatedTotalCostZar);
        Assert.Equal(QuestStatus.AwaitingApproval, view.Status);
    }
}
