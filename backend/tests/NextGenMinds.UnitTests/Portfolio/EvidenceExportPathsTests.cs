using NextGenMinds.Api.Modules.Portfolio.Privacy;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class EvidenceExportPathsTests
{
    private static readonly Guid _child = Guid.NewGuid();
    private static readonly Guid _assignment = Guid.NewGuid();

    [Fact]
    public void Next_FirstFileOfAMission_IsChildProjectMissionNumberOne()
    {
        var path = new EvidenceExportPaths().Next(_child, "Zoë", _assignment, "The Juice Lab!", "m1", "Mix a drink", "image/jpeg");

        Assert.Equal("evidence/zoe/the-juice-lab/mix-a-drink-1.jpg", path);
    }

    [Fact]
    public void Next_SameMissionAgain_CountsUp()
    {
        var paths = new EvidenceExportPaths();
        paths.Next(_child, "Zoe", _assignment, "Lab", "m1", "Mix", "image/jpeg");

        var second = paths.Next(_child, "Zoe", _assignment, "Lab", "m1", "Mix", "audio/webm");

        Assert.Equal("evidence/zoe/lab/mix-2.webm", second);
    }

    [Fact]
    public void Next_TwoChildrenWithTheSameSlug_GetDifferentFolders()
    {
        var paths = new EvidenceExportPaths();

        var first = paths.Next(Guid.NewGuid(), "Zoë", Guid.NewGuid(), "Lab", "m1", "Mix", "image/jpeg");
        var second = paths.Next(Guid.NewGuid(), "Zoe", Guid.NewGuid(), "Lab", "m1", "Mix", "image/jpeg");

        Assert.Equal("evidence/zoe/lab/mix-1.jpg", first);
        Assert.Equal("evidence/zoe-2/lab/mix-1.jpg", second);
    }

    [Fact]
    public void Next_TwoProjectsWithTheSameTitle_AreKeptApart()
    {
        var paths = new EvidenceExportPaths();

        var first = paths.Next(_child, "Zoe", Guid.NewGuid(), "Lab", "m1", "Mix", "image/jpeg");
        var second = paths.Next(_child, "Zoe", Guid.NewGuid(), "Lab", "m1", "Mix", "image/jpeg");

        Assert.Equal("evidence/zoe/lab/mix-1.jpg", first);
        Assert.Equal("evidence/zoe/lab-2/mix-1.jpg", second);
    }

    [Fact]
    public void Next_TwoMissionsWithTheSameTitle_AreKeptApart()
    {
        var paths = new EvidenceExportPaths();

        var first = paths.Next(_child, "Zoe", _assignment, "Lab", "m1", "Mix", "image/jpeg");
        var second = paths.Next(_child, "Zoe", _assignment, "Lab", "m2", "Mix", "image/jpeg");

        Assert.Equal("evidence/zoe/lab/mix-1.jpg", first);
        Assert.Equal("evidence/zoe/lab/mix-2-1.jpg", second);
    }

    [Fact]
    public void Next_NamesWithNothingUsable_FallBackToPlainWords()
    {
        var path = new EvidenceExportPaths().Next(_child, "???", _assignment, "!!!", "key-9", "???", "audio/mp4");

        Assert.Equal("evidence/child/project/key-9-1.m4a", path);
    }

    [Fact]
    public void Next_HostileNames_NeverEscapeTheEvidenceFolder()
    {
        var path = new EvidenceExportPaths().Next(_child, "../../etc", _assignment, "..\\..\\x", "m1", "a/b", "image/jpeg");

        Assert.StartsWith("evidence/", path, StringComparison.Ordinal);
        Assert.DoesNotContain("..", path, StringComparison.Ordinal);
        Assert.DoesNotContain('\\', path);
        Assert.Equal(4, path.Split('/').Length);
    }

    [Fact]
    public void Next_VeryLongTitle_IsShortened()
    {
        var path = new EvidenceExportPaths().Next(_child, "Zoe", _assignment, new string('a', 300), "m1", "Mix", "image/jpeg");

        Assert.True(path.Length < 100);
    }

    [Theory]
    [InlineData("image/jpeg", "jpg")]
    [InlineData("audio/webm", "webm")]
    [InlineData("audio/mp4", "m4a")]
    [InlineData("audio/ogg", "ogg")]
    [InlineData("application/x-whatever", "bin")]
    public void Extension_ContentType_IsMapped(string contentType, string expected)
    {
        Assert.Equal(expected, EvidenceExportPaths.Extension(contentType));
    }
}
