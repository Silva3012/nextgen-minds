using System.Net;
using System.Text.Json;
using Azure.Storage.Blobs;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Portfolio;

/// <summary>QA additions for S3.2: read links cannot write, blob names hold ids only, double confirm, reflection tenancy.</summary>
public sealed class EvidenceHardeningTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<(QuestRequestApiFixture.ChildLogin Child, Guid AssignmentId, string[] Keys)> StartAsync(string name = "Sipho")
    {
        var child = await _fixture.NewChildAsync(name);
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var response = await child.Client.GetAsync($"/assignments/{assignmentId}");
        var keys = (await CookieClient.ReadAsync(response)).GetProperty("missions").EnumerateArray().Select(m => m.GetProperty("key").GetString()!).ToArray();
        return (child, assignmentId, keys);
    }

    [Fact]
    public async Task Put_WithAReadLink_IsRefusedByStorageAndLeavesTheFileAlone()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var original = EvidenceClient.Bytes(1500, 9);
        var id = await _evidence.AddAsync(child.Client, assignmentId, keys[0], bytes: original);
        var listed = await CookieClient.ReadAsync(await child.Client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence"));
        var readUrl = listed.GetProperty("items")[0].GetProperty("url").GetString()!;
        Assert.Equal("r", System.Web.HttpUtility.ParseQueryString(new Uri(readUrl).Query)["sp"]);
        var asUpload = JsonSerializer.SerializeToElement(new
        {
            uploadUrl = readUrl,
            headers = new Dictionary<string, string> { ["x-ms-blob-type"] = "BlockBlob", ["Content-Type"] = "image/jpeg" },
        });

        var put = await EvidenceClient.PutAsync(asUpload, EvidenceClient.Bytes(200, 1));

        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        using var http = new HttpClient();
        Assert.Equal(original, await http.GetByteArrayAsync(readUrl));
        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public async Task Put_AfterConfirm_IsRefusedByStorage()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var original = EvidenceClient.Bytes(1500, 9);
        var requested = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0], sizeBytes: original.Length);
        var upload = await CookieClient.ReadAsync(requested);
        Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(upload, original)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await EvidenceClient.ConfirmAsync(child.Client, upload.GetProperty("evidenceId").GetGuid())).StatusCode);

        var again = await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(200, 1));

        Assert.True(again.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Conflict, $"Overwrite answered {(int)again.StatusCode}");
        var listed = await CookieClient.ReadAsync(await child.Client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence"));
        using var http = new HttpClient();
        Assert.Equal(original, await http.GetByteArrayAsync(listed.GetProperty("items")[0].GetProperty("url").GetString()));
    }

    [Fact]
    public async Task ReadLink_ForOneBlob_CannotReadAnotherBlob()
    {
        var (child, assignmentId, keys) = await StartAsync();
        await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        var listed = await CookieClient.ReadAsync(await child.Client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence"));
        var item = listed.GetProperty("items")[0];
        var readUrl = item.GetProperty("url").GetString()!;
        var other = readUrl.Replace(item.GetProperty("evidenceId").GetGuid().ToString("D"), Guid.NewGuid().ToString("D"), StringComparison.Ordinal);
        using var http = new HttpClient();

        var response = await http.GetAsync(other);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task BlobNames_HoldOnlyIds()
    {
        var (child, assignmentId, keys) = await StartAsync("Sipho");
        await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        await _evidence.AddAsync(child.Client, assignmentId, keys[0], "Audio", "audio/webm");

        var container = new BlobServiceClient(_fixture.BlobConnectionString).GetBlobContainerClient("evidence");
        var names = new List<string>();
        await foreach (var blob in container.GetBlobsAsync())
        {
            names.Add(blob.Name);
        }

        Assert.NotEmpty(names);
        Assert.All(names, name =>
        {
            var parts = name.Split('/');
            Assert.Equal(3, parts.Length);
            Assert.All(parts, part => Assert.True(Guid.TryParseExact(part, "D", out _), $"not an id: {part}"));
        });
    }

    [Fact]
    public async Task Confirm_DoubleTap_BothReturn200AndOnlyOneItemIsListed()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var bytes = EvidenceClient.Bytes(1500);
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0], sizeBytes: bytes.Length));
        await EvidenceClient.PutAsync(upload, bytes);
        var id = upload.GetProperty("evidenceId").GetGuid();

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => EvidenceClient.ConfirmAsync(child.Client, id)));

        Assert.All(results, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var listed = await CookieClient.ReadAsync(await child.Client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence"));
        Assert.Single(listed.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Reflection_AnotherFamily_Returns404()
    {
        var (owner, assignmentId, keys) = await StartAsync("Lwazi");
        var stranger = await _fixture.NewChildAsync("Lerato");
        var path = $"/assignments/{assignmentId}/missions/{keys[0]}/reflection";
        await owner.Client.PutAsync(path, new { text = "mine" });

        var response = await stranger.Client.PutAsync(path, new { text = "overwritten" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var listed = await CookieClient.ReadAsync(await owner.Client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence"));
        Assert.Equal("mine", listed.GetProperty("reflection").GetString());
    }

    [Theory]
    [InlineData("Photo", "image/jpeg", 2 * 1024 * 1024 + 1)]
    [InlineData("Audio", "audio/webm", 3 * 1024 * 1024 + 1)]
    public async Task UploadUrl_OneByteOverTheLimit_Returns400(string kind, string contentType, long size)
    {
        var (child, assignmentId, keys) = await StartAsync();

        var response = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0], kind, contentType, size);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
