using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Pdf;
using static NextGenMinds.UnitTests.Portfolio.PortfolioTestData;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class PortfolioPdfPlannerTests
{
    [Fact]
    public void Select_FewProjects_KeepsAllAndTrimsNothing()
    {
        var projects = new[] { Project("A"), Project("B") };

        var selection = PortfolioPdfPlanner.Select(projects, []);

        Assert.Equal(2, selection.Projects.Count);
        Assert.False(selection.OlderProjectsTrimmed);
        Assert.False(selection.PhotosTrimmed);
    }

    [Fact]
    public void Select_MoreThanTwentyProjects_KeepsTheNewestTwentyAndSaysSo()
    {
        var projects = Enumerable.Range(0, 25).Select(i => Project($"P{i}", lastActivity: T0.AddDays(i))).ToList();

        var selection = PortfolioPdfPlanner.Select(projects, []);

        Assert.Equal(PortfolioPdfLimits.MaxProjects, selection.Projects.Count);
        Assert.True(selection.OlderProjectsTrimmed);
        Assert.Equal("P24", selection.Projects[0].QuestTitle);
        Assert.DoesNotContain(selection.Projects, p => p.QuestTitle is "P0" or "P4");
    }

    [Fact]
    public void Select_ExactlyTwentyProjects_IsNotTrimmed() =>
        Assert.False(PortfolioPdfPlanner.Select([.. Enumerable.Range(0, 20).Select(_ => Project())], []).OlderProjectsTrimmed);

    [Fact]
    public void Select_MoreThanSixtyPhotos_KeepsSixtyFromTheNewestProjectsFirst()
    {
        // 5 projects x 5 missions x 3 photos = 75 photos.
        var projects = Enumerable.Range(0, 5).Select(i => Project($"P{i}", lastActivity: T0.AddDays(i))).ToList();
        var evidence = projects.SelectMany(p => Keys.SelectMany(k => Enumerable.Range(0, 3).Select(_ => Evidence(p.AssignmentId, k)))).ToList();

        var selection = PortfolioPdfPlanner.Select(projects, evidence);

        Assert.Equal(PortfolioPdfLimits.MaxPhotos, selection.Photos.Count);
        Assert.True(selection.PhotosTrimmed);
        var newest = projects[4].AssignmentId;
        Assert.Equal(15, selection.Photos.Count(p => p.AssignmentId == newest));
        var oldest = projects[0].AssignmentId;
        Assert.DoesNotContain(selection.Photos, p => p.AssignmentId == oldest);
    }

    [Fact]
    public void Select_MoreThanThreePhotosOnAMission_KeepsTheFirstThree()
    {
        var project = Project();
        var evidence = Enumerable.Range(0, 5).Select(i => Evidence(project.AssignmentId, "m1", at: T0.AddMinutes(i))).ToList();

        var selection = PortfolioPdfPlanner.Select([project], evidence);

        Assert.Equal(evidence.Take(3).Select(e => e.Id), selection.Photos.Select(p => p.Id));
    }

    [Fact]
    public void Select_VoiceNotes_AreNeverPhotosToDownload()
    {
        var project = Project();

        var selection = PortfolioPdfPlanner.Select([project], [Evidence(project.AssignmentId, "m1", EvidenceKind.Audio)]);

        Assert.Empty(selection.Photos);
    }

    [Fact]
    public void Select_PhotosOfATrimmedOutProject_AreNotDownloaded()
    {
        var projects = Enumerable.Range(0, 21).Select(i => Project(lastActivity: T0.AddDays(i))).ToList();
        var oldest = projects[0];

        var selection = PortfolioPdfPlanner.Select(projects, [Evidence(oldest.AssignmentId, "m1")]);

        Assert.Empty(selection.Photos);
    }
}
