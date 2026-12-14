using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Shared.Safety;
using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class EvidenceValidatorTests
{
    private const long _megabyte = 1024 * 1024;

    private readonly EvidenceValidator _validator = new(new ReflectionScreen(new BlockedTermScreen(QuestFixtures.Data.BlockedTerms)));

    private static UploadUrlRequest Upload(string? kind = "Photo", string? contentType = "image/jpeg", long size = 1000, string? key = "m1") =>
        new(Guid.NewGuid(), key, kind, contentType, size);

    [Fact]
    public void ValidateUpload_APhotoWithinTheLimit_IsValid()
    {
        var result = _validator.ValidateUpload(Upload(size: 2 * _megabyte));

        Assert.True(result.IsValid);
        Assert.Equal(EvidenceKind.Photo, result.Kind);
        Assert.Equal("image/jpeg", result.ContentType);
    }

    [Theory]
    [InlineData("audio/webm")]
    [InlineData("audio/mp4")]
    [InlineData("audio/ogg")]
    [InlineData("Audio/WebM;codecs=opus")]
    [InlineData(" audio/mp4 ; codecs=mp4a.40.2")]
    public void ValidateUpload_AVoiceNoteOfAKnownType_IsValidWithTheParametersDropped(string contentType)
    {
        var result = _validator.ValidateUpload(Upload("audio", contentType, 3 * _megabyte));

        Assert.True(result.IsValid);
        Assert.Equal(EvidenceKind.Audio, result.Kind);
        Assert.DoesNotContain(';', result.ContentType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Video")]
    [InlineData("0")]
    [InlineData("1")]
    public void ValidateUpload_UnknownKind_FailsWithKindInvalid(string? kind)
    {
        var result = _validator.ValidateUpload(Upload(kind));

        Assert.Equal(EvidenceErrorCodes.KindInvalid, result.Codes[EvidenceFields.Kind]);
    }

    [Theory]
    [InlineData("Photo", "image/png")]
    [InlineData("Photo", "image/heic")]
    [InlineData("Photo", "audio/webm")]
    [InlineData("Photo", null)]
    [InlineData("Audio", "image/jpeg")]
    [InlineData("Audio", "audio/mpeg")]
    [InlineData("Audio", "video/webm")]
    public void ValidateUpload_TypeNotAllowedForTheKind_FailsWithContentTypeNotAllowed(string kind, string? contentType)
    {
        var result = _validator.ValidateUpload(Upload(kind, contentType));

        Assert.Equal(EvidenceErrorCodes.ContentTypeNotAllowed, result.Codes[EvidenceFields.ContentType]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void ValidateUpload_NoSize_FailsWithSizeRequired(long size)
    {
        var result = _validator.ValidateUpload(Upload(size: size));

        Assert.Equal(EvidenceErrorCodes.SizeRequired, result.Codes[EvidenceFields.SizeBytes]);
    }

    [Theory]
    [InlineData("Photo", "image/jpeg", (2 * _megabyte) + 1)]
    [InlineData("Audio", "audio/webm", (3 * _megabyte) + 1)]
    public void ValidateUpload_OverTheLimit_FailsWithSizeTooLarge(string kind, string contentType, long size)
    {
        var result = _validator.ValidateUpload(Upload(kind, contentType, size));

        Assert.Equal(EvidenceErrorCodes.SizeTooLarge, result.Codes[EvidenceFields.SizeBytes]);
    }

    [Fact]
    public void ValidateUpload_AudioBetweenThePhotoAndAudioLimits_IsValid() =>
        Assert.True(_validator.ValidateUpload(Upload("Audio", "audio/webm", (2 * _megabyte) + 1)).IsValid);

    [Fact]
    public void ValidateReflection_TextWithSpaces_IsTrimmed()
    {
        var result = _validator.ValidateReflection(new ReflectionRequest("  It was cold  "));

        Assert.True(result.IsValid);
        Assert.Equal("It was cold", result.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateReflection_Empty_IsValidAndMeansClear(string? text)
    {
        var result = _validator.ValidateReflection(new ReflectionRequest(text));

        Assert.True(result.IsValid);
        Assert.Equal(string.Empty, result.Text);
    }

    [Fact]
    public void ValidateReflection_ExactlyTheMaximum_IsValid() =>
        Assert.True(_validator.ValidateReflection(new ReflectionRequest(new string('a', ReflectionRules.MaxLength))).IsValid);

    [Fact]
    public void ValidateReflection_OneOverTheMaximum_FailsWithTooLong()
    {
        var result = _validator.ValidateReflection(new ReflectionRequest(new string('a', ReflectionRules.MaxLength + 1)));

        Assert.Equal(EvidenceErrorCodes.ReflectionTooLong, result.Codes[EvidenceFields.Text]);
    }

    [Fact]
    public void ValidateReflection_SpacesDoNotCountTowardsTheMaximum() =>
        Assert.True(_validator.ValidateReflection(new ReflectionRequest("  " + new string('a', ReflectionRules.MaxLength) + "  ")).IsValid);

    [Fact]
    public void ValidateReflection_PhoneNumber_FailsWithPersonalDetailsAndAFriendlyMessage()
    {
        var result = _validator.ValidateReflection(new ReflectionRequest("call me 0821234567"));

        Assert.Equal(EvidenceErrorCodes.ReflectionPersonalDetails, result.Codes[EvidenceFields.Text]);
        Assert.Contains("numbers", result.Errors[EvidenceFields.Text][0], StringComparison.Ordinal);
    }

    [Fact]
    public void ValidateReflection_BlockedTerm_FailsWithNotAllowed()
    {
        var term = QuestFixtures.Data.BlockedTerms.First();

        var result = _validator.ValidateReflection(new ReflectionRequest($"we found a {term}"));

        Assert.Equal(EvidenceErrorCodes.ReflectionNotAllowed, result.Codes[EvidenceFields.Text]);
    }
}
