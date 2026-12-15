using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Portfolio.Projects;
using NextGenMinds.Api.Modules.Quests.Model;
using static NextGenMinds.UnitTests.Portfolio.PortfolioTestData;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class PortfolioViewBuilderTests
{
    private static string Url(string blob) => $"https://storage.test/{blob}?sig=x";

    [Fact]
    public void Build_NoProjects_HasNameLevelsBadgesAndNoProjects()
    {
        var view = PortfolioViewBuilder.Build(Data(), Url);

        Assert.Equal("Sipho", view.ChildName);
        Assert.Equal(4, view.Pillars.Count);
        Assert.Empty(view.Badges);
        Assert.Empty(view.Projects);
    }

    [Fact]
    public void Build_UnfinishedProject_IsInProgressWithCounts()
    {
        var project = Project(doneCount: 3);

        var card = Assert.Single(PortfolioViewBuilder.Build(Data([project]), Url).Projects);

        Assert.Equal(ProjectStatus.InProgress, card.Status);
        Assert.Equal(3, card.MissionsDone);
        Assert.Equal(5, card.MissionsTotal);
        Assert.False(card.HasStamp);
        Assert.Null(card.Cover);
    }

    [Fact]
    public void Build_FinishedProjectWithStampBadge_IsFinishedWithStamp()
    {
        var project = Project(doneCount: 5, finished: true);
        var stamp = new BadgeView(PortfolioViewBuilder.StampKey(project.AssignmentId), "Quest stamp", null, project.QuestTitle, T0);
        var progress = EmptyProgress() with { Badges = [stamp] };

        var card = Assert.Single(PortfolioViewBuilder.Build(Data([project], progress: progress), Url).Projects);

        Assert.Equal(ProjectStatus.Finished, card.Status);
        Assert.True(card.HasStamp);
    }

    [Fact]
    public void Build_FinishedProjectWithoutStampBadge_HasNoStamp()
    {
        var project = Project(doneCount: 5, finished: true);

        var card = Assert.Single(PortfolioViewBuilder.Build(Data([project]), Url).Projects);

        Assert.False(card.HasStamp);
    }

    [Fact]
    public void Build_AnotherProjectsStamp_DoesNotLeakOntoThisOne()
    {
        var mine = Project(doneCount: 5, finished: true);
        var other = Project(doneCount: 5, finished: true);
        var stamp = new BadgeView(PortfolioViewBuilder.StampKey(other.AssignmentId), "Quest stamp", null, "x", T0);
        var progress = EmptyProgress() with { Badges = [stamp] };

        var cards = PortfolioViewBuilder.Build(Data([mine, other], progress: progress), Url).Projects;

        Assert.False(cards.Single(c => c.AssignmentId == mine.AssignmentId).HasStamp);
        Assert.True(cards.Single(c => c.AssignmentId == other.AssignmentId).HasStamp);
    }

    [Fact]
    public void Build_EvidenceOnSomeMissions_ListsThosePillarsInOrderWithShowLast()
    {
        var project = Project(doneCount: 5);
        var evidence = new[]
        {
            Evidence(project.AssignmentId, "show", EvidenceKind.Audio),
            Evidence(project.AssignmentId, "m3"),
            Evidence(project.AssignmentId, "m1"),
            Evidence(project.AssignmentId, "m1"), // two on one mission: one pillar
        };

        var card = Assert.Single(PortfolioViewBuilder.Build(Data([project], evidence), Url).Projects);

        Assert.Equal([Pillar.Create, Pillar.Engineer, Pillar.Show], card.PillarsWithEvidence);
    }

    [Fact]
    public void Build_EvidenceOfAnotherProject_IsIgnored()
    {
        var project = Project(doneCount: 1);
        var evidence = new[] { Evidence(Guid.NewGuid(), "m1") };

        var card = Assert.Single(PortfolioViewBuilder.Build(Data([project], evidence), Url).Projects);

        Assert.Empty(card.PillarsWithEvidence);
        Assert.Null(card.Cover);
    }

    [Fact]
    public void Build_SeveralPhotos_CoverIsTheLatestPhotoAndNeverAVoiceNote()
    {
        var project = Project(doneCount: 2);
        var older = Evidence(project.AssignmentId, "m1", at: T0.AddHours(1));
        var latest = Evidence(project.AssignmentId, "m2", at: T0.AddHours(2));
        var voice = Evidence(project.AssignmentId, "m2", EvidenceKind.Audio, T0.AddHours(3));

        var card = Assert.Single(PortfolioViewBuilder.Build(Data([project], [older, latest, voice]), Url).Projects);

        Assert.Equal(latest.Id, card.Cover!.EvidenceId);
        Assert.Equal(Url(latest.BlobName), card.Cover.Url);
    }

    [Fact]
    public void Build_OnlyAVoiceNote_HasNoCoverButCountsTheMission()
    {
        var project = Project(doneCount: 1);

        var card = Assert.Single(PortfolioViewBuilder.Build(Data([project], [Evidence(project.AssignmentId, "m1", EvidenceKind.Audio)]), Url).Projects);

        Assert.Null(card.Cover);
        Assert.Equal([Pillar.Create], card.PillarsWithEvidence);
    }

    [Fact]
    public void Build_SeveralProjects_NewestActivityFirst()
    {
        var old = Project("Old", lastActivity: T0);
        var recent = Project("Recent", lastActivity: T0.AddDays(2));
        var middle = Project("Middle", lastActivity: T0.AddDays(1));

        var titles = PortfolioViewBuilder.Build(Data([old, recent, middle]), Url).Projects.Select(p => p.QuestTitle);

        Assert.Equal(["Recent", "Middle", "Old"], titles);
    }
}
