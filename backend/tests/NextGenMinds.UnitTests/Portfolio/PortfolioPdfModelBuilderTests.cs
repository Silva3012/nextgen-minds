using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Pdf;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Portfolio.Projects;
using static NextGenMinds.UnitTests.Portfolio.PortfolioTestData;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class PortfolioPdfModelBuilderTests
{
    private static readonly DateOnly _day = new(2026, 12, 15);

    private static PortfolioPdfModel Build(PortfolioData data, Dictionary<Guid, byte[]>? bytes = null)
    {
        var selection = PortfolioPdfPlanner.Select(data.Projects, data.Evidence);
        return PortfolioPdfModelBuilder.Build(data, selection, bytes ?? [], _day);
    }

    [Fact]
    public void Build_ProjectWithEvidenceAndReflection_MapsEachMissionInOrder()
    {
        var project = Project(doneCount: 2);
        var photo = Evidence(project.AssignmentId, "m1");
        var voice = Evidence(project.AssignmentId, "m2", EvidenceKind.Audio);
        var data = Data([project], [photo, voice], reflections: new Dictionary<(Guid, string), string> { [(project.AssignmentId, "m1")] = "Surprise" });

        var model = Build(data, new() { [photo.Id] = [1, 2, 3] });

        var pdf = Assert.Single(model.Projects);
        Assert.Equal(["m1", "m2", "m3", "m4", "show"], pdf.Missions.Select((_, i) => Keys[i]));
        Assert.Equal(2, pdf.MissionsDone);
        Assert.Equal(5, pdf.MissionsTotal);
        Assert.False(pdf.Finished);
        Assert.Equal("Surprise", pdf.Missions[0].Reflection);
        Assert.Single(pdf.Missions[0].Photos);
        Assert.Equal(1, pdf.Missions[1].VoiceNotes);
        Assert.Empty(pdf.Missions[1].Photos);
        Assert.False(pdf.Missions[2].Done);
    }

    [Fact]
    public void Build_PhotoThatWasNotDownloaded_IsLeftOutWithoutFailing()
    {
        var project = Project(doneCount: 1);
        var data = Data([project], [Evidence(project.AssignmentId, "m1")]);

        var model = Build(data);

        Assert.Empty(model.Projects[0].Missions[0].Photos);
    }

    [Fact]
    public void Build_Stamp_ComesFromTheBadgeOfThatProject()
    {
        var project = Project(doneCount: 5, finished: true);
        var progress = EmptyProgress() with { Badges = [new BadgeView(PortfolioViewBuilder.StampKey(project.AssignmentId), "Quest stamp", null, "x", T0)] };

        var model = Build(Data([project], progress: progress));

        Assert.True(model.Projects[0].HasStamp);
        Assert.True(model.Projects[0].Finished);
    }

    [Fact]
    public void Build_CarriesTheNameDateLevelsAndTrimFlags()
    {
        var projects = Enumerable.Range(0, 21).Select(i => Project(lastActivity: T0.AddDays(i))).ToList();

        var model = Build(Data(projects, name: "Lerato"));

        Assert.Equal("Lerato", model.ChildName);
        Assert.Equal(_day, model.MadeOn);
        Assert.Equal(4, model.Pillars.Count);
        Assert.Equal(PortfolioPdfLimits.MaxProjects, model.Projects.Count);
        Assert.True(model.OlderProjectsTrimmed);
    }
}
