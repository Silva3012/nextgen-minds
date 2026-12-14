using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class EvidenceRulesTests
{
    [Fact]
    public void Limits_MatchDecisionD028()
    {
        Assert.Equal(2L * 1024 * 1024, EvidenceRules.MaxBytes(EvidenceKind.Photo));
        Assert.Equal(3L * 1024 * 1024, EvidenceRules.MaxBytes(EvidenceKind.Audio));
        Assert.Equal(3, EvidenceRules.MaxPerMission(EvidenceKind.Photo));
        Assert.Equal(2, EvidenceRules.MaxPerMission(EvidenceKind.Audio));
        Assert.Equal(TimeSpan.FromMinutes(15), EvidenceRules.PendingLifetime);
    }

    [Fact]
    public void BlobNameFor_Ids_HoldsOnlyTheThreeIds()
    {
        var family = Guid.NewGuid();
        var assignment = Guid.NewGuid();
        var evidence = Guid.NewGuid();

        var name = EvidenceRules.BlobNameFor(family, assignment, evidence);

        Assert.Equal($"{family:D}/{assignment:D}/{evidence:D}", name);
    }

    [Theory]
    [InlineData("AUDIO/WEBM", "audio/webm")]
    [InlineData("audio/webm;codecs=opus", "audio/webm")]
    [InlineData("  image/jpeg  ", "image/jpeg")]
    [InlineData("", "")]
    public void NormaliseContentType_Input_ReturnsLowerCaseMediaTypeOnly(string input, string expected) =>
        Assert.Equal(expected, EvidenceRules.NormaliseContentType(input));
}
