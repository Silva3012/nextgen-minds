using System.Net;
using Azure.Storage.Blobs;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Portfolio;

/// <summary>D-030: on confirm the API reads the first bytes of the blob and refuses a file that is not what it was announced as.</summary>
public sealed class UploadSignatureTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. new byte[200]];

    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<(QuestRequestApiFixture.ChildLogin Child, Guid AssignmentId, string Key, Guid FamilyId)> StartAsync()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var response = await child.Client.GetAsync($"/assignments/{assignmentId}");
        var key = (await CookieClient.ReadAsync(response)).GetProperty("missions")[0].GetProperty("key").GetString()!;
        var familyId = await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM missions."QuestAssignments" WHERE "Id" = '{assignmentId}'""");
        return (child, assignmentId, key, familyId);
    }

    private BlobClient BlobOf(Guid familyId, Guid assignmentId, Guid evidenceId) =>
        new BlobServiceClient(_fixture.BlobConnectionString)
            .GetBlobContainerClient("evidence")
            .GetBlobClient($"{familyId:D}/{assignmentId:D}/{evidenceId:D}");

    /// <summary>Uploads <paramref name="bytes"/> under the announced type and confirms. Returns the confirm response, the id and the blob.</summary>
    private async Task<(HttpResponseMessage Confirm, Guid Id, BlobClient Blob)> UploadAndConfirmAsync(
        string kind,
        string contentType,
        byte[] bytes)
    {
        var (child, assignmentId, key, familyId) = await StartAsync();
        var requested = await _evidence.RequestUploadAsync(child.Client, assignmentId, key, kind, contentType, bytes.Length);
        Assert.Equal(HttpStatusCode.Created, requested.StatusCode);
        var upload = await CookieClient.ReadAsync(requested);
        Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(upload, bytes)).StatusCode);
        var id = upload.GetProperty("evidenceId").GetGuid();
        var blob = BlobOf(familyId, assignmentId, id);
        Assert.True(await blob.ExistsAsync());

        return (await EvidenceClient.ConfirmAsync(child.Client, id), id, blob);
    }

    private async Task AssertRefusedAndGoneAsync(HttpResponseMessage confirm, Guid id, BlobClient blob)
    {
        Assert.Equal(HttpStatusCode.BadRequest, confirm.StatusCode);
        Assert.Equal("upload_invalid", (await CookieClient.ReadAsync(confirm)).GetProperty("code").GetString());
        Assert.False(await blob.ExistsAsync());
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM portfolio."Evidence" WHERE "Id" = '{id}'"""));
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM insights."UsageEvents" WHERE "SubjectId" = '{id}'""")); // a refused file is not "evidence added"
    }

    [Fact]
    public async Task Confirm_PngAnnouncedAsJpeg_Returns400UploadInvalidAndDeletesTheBlobAndTheRow()
    {
        var (confirm, id, blob) = await UploadAndConfirmAsync("Photo", "image/jpeg", _png);

        await AssertRefusedAndGoneAsync(confirm, id, blob);
    }

    [Fact]
    public async Task Confirm_PhotoShorterThanTheMagic_IsRefused()
    {
        var (confirm, id, blob) = await UploadAndConfirmAsync("Photo", "image/jpeg", [0xFF, 0xD8]);

        await AssertRefusedAndGoneAsync(confirm, id, blob);
    }

    [Fact]
    public async Task Confirm_OggBytesAnnouncedAsWebm_IsRefusedAndTheBlobDeleted()
    {
        var (confirm, id, blob) = await UploadAndConfirmAsync("Audio", "audio/webm", EvidenceClient.AudioBytes("audio/ogg", 500));

        await AssertRefusedAndGoneAsync(confirm, id, blob);
    }

    [Fact]
    public async Task Confirm_JpegBytesAnnouncedAsAudio_IsRefusedAndTheBlobDeleted()
    {
        var (confirm, id, blob) = await UploadAndConfirmAsync("Audio", "audio/mp4", EvidenceClient.Bytes(500));

        await AssertRefusedAndGoneAsync(confirm, id, blob);
    }

    [Theory]
    [InlineData("audio/webm")]
    [InlineData("audio/ogg")]
    [InlineData("audio/mp4")]
    [InlineData("audio/webm;codecs=opus")]
    public async Task Confirm_AudioWithItsOwnMagic_IsAccepted(string contentType)
    {
        var (confirm, _, blob) = await UploadAndConfirmAsync("Audio", contentType, EvidenceClient.AudioBytes(contentType, 800));

        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.True(await blob.ExistsAsync());
    }

    [Fact]
    public async Task Confirm_RealJpegStart_IsAccepted()
    {
        var (confirm, _, blob) = await UploadAndConfirmAsync("Photo", "image/jpeg", [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[300]]);

        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.True(await blob.ExistsAsync());
    }

    [Fact]
    public async Task Confirm_RefusedForItsBytes_LeavesTheChildFreeToUploadAgain()
    {
        var (child, assignmentId, key, _) = await StartAsync();
        var requested = await _evidence.RequestUploadAsync(child.Client, assignmentId, key, sizeBytes: _png.Length);
        var upload = await CookieClient.ReadAsync(requested);
        await EvidenceClient.PutAsync(upload, _png);
        Assert.Equal(HttpStatusCode.BadRequest, (await EvidenceClient.ConfirmAsync(child.Client, upload.GetProperty("evidenceId").GetGuid())).StatusCode);

        var again = await _evidence.AddAsync(child.Client, assignmentId, key);

        Assert.NotEqual(Guid.Empty, again);
    }
}
