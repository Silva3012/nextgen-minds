using System.Text;
using NextGenMinds.Api.Modules.Portfolio.Evidence;

namespace NextGenMinds.UnitTests.Portfolio;

/// <summary>D-030: the first bytes of a stored file must fit the type it was announced as.</summary>
public sealed class EvidenceSignaturesTests
{
    private static byte[] Head(params byte[] start) => [.. start, .. new byte[16 - start.Length]];

    private static byte[] Mp4Head(string brand = "M4A ") => [0, 0, 0, 0x20, .. Encoding.ASCII.GetBytes("ftyp" + brand)];

    [Fact]
    public void Matches_JpegMagic_AcceptsAPhoto()
    {
        Assert.True(EvidenceSignatures.Matches("image/jpeg", Head(0xFF, 0xD8, 0xFF, 0xE0)));
    }

    [Theory]
    [InlineData(0x89, 0x50, 0x4E)] // PNG
    [InlineData(0x47, 0x49, 0x46)] // GIF
    [InlineData(0xFF, 0xD8, 0x00)] // almost
    [InlineData(0x00, 0x00, 0x00)]
    public void Matches_NotJpegMagic_RefusesAPhoto(byte first, byte second, byte third)
    {
        Assert.False(EvidenceSignatures.Matches("image/jpeg", Head(first, second, third)));
    }

    [Fact]
    public void Matches_TooShortForTheMagic_Refuses()
    {
        Assert.False(EvidenceSignatures.Matches("image/jpeg", [0xFF, 0xD8]));
        Assert.False(EvidenceSignatures.Matches("image/jpeg", []));
        Assert.False(EvidenceSignatures.Matches("audio/mp4", [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y']));
    }

    [Fact]
    public void Matches_WebmEbmlHeader_AcceptsAudioWebm()
    {
        Assert.True(EvidenceSignatures.Matches("audio/webm", Head(0x1A, 0x45, 0xDF, 0xA3)));
        Assert.False(EvidenceSignatures.Matches("audio/webm", Head(0x1A, 0x45, 0xDF, 0x00)));
    }

    [Fact]
    public void Matches_OggS_AcceptsAudioOgg()
    {
        Assert.True(EvidenceSignatures.Matches("audio/ogg", Encoding.ASCII.GetBytes("OggS\0\u0002")));
        Assert.False(EvidenceSignatures.Matches("audio/ogg", Encoding.ASCII.GetBytes("RIFF....WAVE")));
    }

    [Theory]
    [InlineData("M4A ")]
    [InlineData("isom")]
    [InlineData("mp42")]
    public void Matches_FtypAtOffsetFour_AcceptsAudioMp4(string brand)
    {
        Assert.True(EvidenceSignatures.Matches("audio/mp4", Mp4Head(brand)));
    }

    [Fact]
    public void Matches_FtypNotAtOffsetFour_RefusesAudioMp4()
    {
        Assert.False(EvidenceSignatures.Matches("audio/mp4", [.. Encoding.ASCII.GetBytes("ftyp"), 0, 0, 0, 0, 0, 0, 0, 0]));
    }

    [Fact]
    public void Matches_AnotherTypesMagic_Refuses()
    {
        // A real WebM file announced as Ogg, a JPEG announced as audio, and the reverse.
        Assert.False(EvidenceSignatures.Matches("audio/ogg", Head(0x1A, 0x45, 0xDF, 0xA3)));
        Assert.False(EvidenceSignatures.Matches("audio/webm", Head(0xFF, 0xD8, 0xFF)));
        Assert.False(EvidenceSignatures.Matches("image/jpeg", Mp4Head()));
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("audio/mpeg")]
    [InlineData("text/html")]
    [InlineData("")]
    public void Matches_ATypeWeDoNotStore_NeverMatches(string contentType)
    {
        Assert.False(EvidenceSignatures.Matches(contentType, Head(0xFF, 0xD8, 0xFF)));
    }

    [Fact]
    public void HeadBytes_CoversTheLongestCheck()
    {
        Assert.True(EvidenceSignatures.HeadBytes >= 8);
    }
}
