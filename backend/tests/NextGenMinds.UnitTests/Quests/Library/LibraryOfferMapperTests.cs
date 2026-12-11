using NextGenMinds.Api.Modules.Quests.Library;

namespace NextGenMinds.UnitTests.Quests.Library;

public sealed class LibraryOfferMapperTests
{
    [Fact]
    public void ToOffer_AQuest_CarriesTheTitleMissionCountSessionsAndMinutes()
    {
        var quest = QuestFixtures.JuiceLab();
        var id = Guid.NewGuid();

        var offer = LibraryOfferMapper.ToOffer(id, quest, ["football"], 6, 45);

        Assert.Equal(id, offer.LibraryQuestId);
        Assert.Equal(quest.Title, offer.Title);
        Assert.Equal(quest.Missions.Count, offer.MissionCount);
        Assert.Equal(6, offer.Sessions);
        Assert.Equal(45, offer.MinutesPerSession);
    }

    [Fact]
    public void ToOffer_InterestKeys_BecomeDisplayWordsInOrder()
    {
        var offer = LibraryOfferMapper.ToOffer(Guid.NewGuid(), QuestFixtures.JuiceLab(), ["music", "football"], 6, 45);

        Assert.Equal(["Music", "Football"], offer.Interests);
    }

    [Fact]
    public void ToOffer_AnUnknownKey_IsLeftOut()
    {
        var offer = LibraryOfferMapper.ToOffer(Guid.NewGuid(), QuestFixtures.JuiceLab(), ["football", "my own words"], 6, 45);

        Assert.Equal(["Football"], offer.Interests);
    }
}
