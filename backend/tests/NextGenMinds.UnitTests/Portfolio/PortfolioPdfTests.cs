using System.Text;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Pdf;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Quests.Model;
using QuestPDF.Fluent;
using static NextGenMinds.UnitTests.Portfolio.PortfolioTestData;

namespace NextGenMinds.UnitTests.Portfolio;

/// <summary>The layout renders without a database or storage: the document is fed plain data.</summary>
public sealed class PortfolioPdfTests
{
    public PortfolioPdfTests() => PdfSettings.Apply();

    private static PdfMission Mission(Pillar pillar, bool done = true, string? reflection = null, int photos = 0, int voice = 0) =>
        new(pillar, $"{pillar} mission", done, reflection, [.. Enumerable.Range(0, photos).Select(_ => Jpeg())], voice);

    private static PdfProject Project(string title, bool finished, bool stamp, params PdfMission[] missions) =>
        new(title, finished, missions.Count(m => m.Done), missions.Length, stamp, missions);

    private static PortfolioPdfModel Model(IReadOnlyList<PdfProject>? projects = null, bool older = false, bool photos = false, string name = "Sipho") =>
        new(
            name,
            new DateOnly(2026, 12, 15),
            EmptyProgress().Pillars,
            [new BadgeView("first-mission", "First mission", null, null, T0)],
            projects ?? [],
            older,
            photos);

    private static int PageCount(PortfolioPdfModel model) => new PortfolioPdf(model).GenerateImages().Count();

    private static byte[] Render(PortfolioPdfModel model) => new PortfolioPdf(model).GeneratePdf();

    [Fact]
    public void Render_NoProjects_MakesAOnePagePdf()
    {
        var bytes = Render(Model());

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(bytes, 0, 4), StringComparison.Ordinal);
        Assert.Equal(1, PageCount(Model()));
    }

    [Fact]
    public void Render_FinishedProjectWithPhotosReflectionAndVoiceNote_StartsASectionOnANewPage()
    {
        var project = Project(
            "Juice lab", true, true,
            Mission(Pillar.Create, reflection: "The colours mixed", photos: 3),
            Mission(Pillar.Discover, photos: 1),
            Mission(Pillar.Engineer, voice: 2),
            Mission(Pillar.Build, photos: 2),
            Mission(Pillar.Show, photos: 1));
        var model = Model([project]);

        var bytes = Render(model);

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(bytes, 0, 4), StringComparison.Ordinal);
        Assert.True(PageCount(model) >= 2);
        Assert.True(bytes.Length < 1_000_000, $"{bytes.Length} bytes");
    }

    [Fact]
    public void Render_ProjectWithNoPhotos_StillRenders()
    {
        var model = Model([Project("Bridge", false, false, Mission(Pillar.Create, done: false), Mission(Pillar.Show, done: false))]);

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(Render(model), 0, 4), StringComparison.Ordinal);
        Assert.True(PageCount(model) >= 2);
    }

    [Fact]
    public void Render_VoiceNoteOnlyMission_StillRenders()
    {
        var model = Model([Project("Song", true, true, Mission(Pillar.Create, voice: 1))]);

        Assert.True(PageCount(model) >= 2);
    }

    [Fact]
    public void Render_TrimNotes_StillRender()
    {
        var model = Model([Project("A", true, false, Mission(Pillar.Create))], older: true, photos: true);

        Assert.True(PageCount(model) >= 2);
    }

    [Fact]
    public void Render_TwentyProjectsOfPhotos_StaysWellUnderTenMegabytes()
    {
        var projects = Enumerable.Range(0, PortfolioPdfLimits.MaxProjects)
            .Select(i => Project($"Project {i}", true, true, Mission(Pillar.Create, photos: 3)))
            .ToList();

        var bytes = Render(Model(projects));

        Assert.True(bytes.Length < 10 * 1024 * 1024, $"{bytes.Length} bytes");
    }

    [Fact]
    public void Render_ChildTextWithEmojiAndMarkup_IsDrawnAsPlainTextWithoutFailing()
    {
        var model = Model(
            [Project("Robot <b>zoo</b> 🤖", true, false, Mission(Pillar.Create, reflection: "It went <script>alert(1)</script> 😀 wow"))],
            name: "Zoë 🙂");

        Assert.True(PageCount(model) >= 2);
    }

    [Fact]
    public void Render_LongTitleAndReflection_WrapsOverPages()
    {
        var model = Model([Project(new string('W', 400), true, false, Mission(Pillar.Create, reflection: string.Join(' ', Enumerable.Repeat("surprising", 600))))]);

        Assert.True(PageCount(model) >= 2);
    }

    [Fact]
    public void CanDecode_ARealJpegIsTrueAndGarbageIsFalse()
    {
        Assert.True(PdfPhotos.CanDecode(Jpeg()));
        Assert.False(PdfPhotos.CanDecode([7, 7, 7, 7, 7]));
        Assert.False(PdfPhotos.CanDecode([]));
    }
}
