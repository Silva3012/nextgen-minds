using System.Net;
using System.Text.Json;
using Azure.Storage.Blobs;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Portfolio;

public sealed class EvidenceEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private const int _megabyte = 1024 * 1024;

    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<string[]> KeysAsync(CookieClient client, Guid assignmentId)
    {
        var response = await client.GetAsync($"/assignments/{assignmentId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await CookieClient.ReadAsync(response)).GetProperty("missions").EnumerateArray().Select(m => m.GetProperty("key").GetString()!)];
    }

    private async Task<(QuestRequestApiFixture.ChildLogin Child, Guid AssignmentId, string[] Keys)> StartAsync(string name = "Sipho")
    {
        var child = await _fixture.NewChildAsync(name);
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        return (child, assignmentId, await KeysAsync(child.Client, assignmentId));
    }

    private static Task<HttpResponseMessage> CompleteAsync(CookieClient client, Guid assignmentId, string key) =>
        client.PostAsync($"/assignments/{assignmentId}/missions/{key}/complete");

    private static async Task<JsonElement> ListAsync(CookieClient client, Guid assignmentId, string key)
    {
        var response = await client.GetAsync($"/assignments/{assignmentId}/missions/{key}/evidence");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await CookieClient.ReadAsync(response);
    }

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await CookieClient.ReadAsync(response)).GetProperty("code").GetString();

    private static async Task<string?> FieldCodeAsync(HttpResponseMessage response, string field) =>
        (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty(field).GetString();

    private BlobClient BlobOf(Guid assignmentId, Guid evidenceId, Guid familyId) =>
        new BlobServiceClient(_fixture.BlobConnectionString)
            .GetBlobContainerClient("evidence")
            .GetBlobClient($"{familyId:D}/{assignmentId:D}/{evidenceId:D}");

    private async Task<Guid> FamilyOfAsync(Guid assignmentId) =>
        (await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM missions."QuestAssignments" WHERE "Id" = '{assignmentId}'"""));

    // ---- The happy path and the shape of the upload link ----

    [Fact]
    public async Task Upload_PhotoThenConfirm_IsListedWithAWorkingReadLink()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var bytes = EvidenceClient.Bytes(1500, 42);

        var requested = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0], sizeBytes: bytes.Length);
        Assert.Equal(HttpStatusCode.Created, requested.StatusCode);
        var upload = await CookieClient.ReadAsync(requested);
        var put = await EvidenceClient.PutAsync(upload, bytes);
        Assert.Equal(HttpStatusCode.Created, put.StatusCode);
        var confirmed = await EvidenceClient.ConfirmAsync(child.Client, upload.GetProperty("evidenceId").GetGuid());

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        var listed = await ListAsync(child.Client, assignmentId, keys[0]);
        var item = Assert.Single(listed.GetProperty("items").EnumerateArray());
        Assert.Equal("Photo", item.GetProperty("kind").GetString());
        Assert.Equal("image/jpeg", item.GetProperty("contentType").GetString());
        Assert.Equal(upload.GetProperty("evidenceId").GetGuid(), item.GetProperty("evidenceId").GetGuid());
        using var http = new HttpClient();
        Assert.Equal(bytes, await http.GetByteArrayAsync(item.GetProperty("url").GetString()));
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("reflection").ValueKind);
    }

    [Fact]
    public async Task UploadUrl_Issued_ListsTheHeadersAndIsCreateOnlyForFiveMinutes()
    {
        var (child, assignmentId, keys) = await StartAsync();

        var requested = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]);

        var upload = await CookieClient.ReadAsync(requested);
        Assert.Equal("BlockBlob", upload.GetProperty("headers").GetProperty("x-ms-blob-type").GetString());
        Assert.Equal("image/jpeg", upload.GetProperty("headers").GetProperty("Content-Type").GetString());
        var url = new Uri(upload.GetProperty("uploadUrl").GetString()!);
        var query = System.Web.HttpUtility.ParseQueryString(url.Query);
        Assert.Equal("c", query["sp"]);
        var expires = DateTimeOffset.Parse(query["se"]!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(upload.GetProperty("expiresAt").GetDateTimeOffset(), expires);
        Assert.InRange((expires - _fixture.Clock.GetUtcNow()).TotalSeconds, 290, 310);
        var family = await FamilyOfAsync(assignmentId);
        Assert.EndsWith($"/{family:D}/{assignmentId:D}/{upload.GetProperty("evidenceId").GetGuid():D}", url.AbsolutePath, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Upload_VoiceNoteWithCodecParameter_IsAcceptedAsPlainType()
    {
        var (child, assignmentId, keys) = await StartAsync();

        var id = await _evidence.AddAsync(child.Client, assignmentId, keys[0], "Audio", "audio/webm;codecs=opus");

        var item = Assert.Single((await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items").EnumerateArray());
        Assert.Equal(id, item.GetProperty("evidenceId").GetGuid());
        Assert.Equal("audio/webm", item.GetProperty("contentType").GetString());
    }

    // ---- What storage itself refuses ----

    [Fact]
    public async Task Put_ExpiredLink_IsRefusedByStorage()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var now = _fixture.Clock.GetUtcNow();
        try
        {
            _fixture.Clock.SetTo(DateTimeOffset.UtcNow.AddHours(-1));
            var upload = await CookieClient.ReadAsync(await child.Client.PostAsync(
                "/evidence/upload-url",
                new { assignmentId, missionKey = keys[0], kind = "Photo", contentType = "image/jpeg", sizeBytes = 100 }));

            var put = await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100));

            Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        }
        finally
        {
            _fixture.Clock.SetTo(now);
        }
    }

    [Fact]
    public async Task Put_LinkChangedToAnotherBlob_IsRefusedByStorage()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]));
        var original = upload.GetProperty("uploadUrl").GetString()!;
        var evidenceId = upload.GetProperty("evidenceId").GetGuid();
        var other = original.Replace(evidenceId.ToString("D"), Guid.NewGuid().ToString("D"), StringComparison.Ordinal);
        var tampered = JsonSerializer.SerializeToElement(new { uploadUrl = other, headers = upload.GetProperty("headers") });

        var put = await EvidenceClient.PutAsync(tampered, EvidenceClient.Bytes(100));

        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
    }

    [Fact]
    public async Task Get_WithTheUploadLink_IsRefusedByStorage()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]));
        await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100));
        using var http = new HttpClient();

        var read = await http.GetAsync(upload.GetProperty("uploadUrl").GetString());

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
    }

    // ---- Confirm checks the real file ----

    [Fact]
    public async Task Confirm_NothingUploaded_Returns400UploadInvalidAndKeepsTheRowForARetry()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]));
        var id = upload.GetProperty("evidenceId").GetGuid();

        var first = await EvidenceClient.ConfirmAsync(child.Client, id);
        await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100));
        var second = await EvidenceClient.ConfirmAsync(child.Client, id);

        Assert.Equal(HttpStatusCode.BadRequest, first.StatusCode);
        Assert.Equal("upload_invalid", await CodeAsync(first));
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public async Task Confirm_FileOverTheLimit_DeletesTheBlobAndTheRowAndReturns400()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0], sizeBytes: 1000));
        var id = upload.GetProperty("evidenceId").GetGuid();
        Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes((2 * _megabyte) + 1))).StatusCode);
        var blob = BlobOf(assignmentId, id, await FamilyOfAsync(assignmentId));
        Assert.True(await blob.ExistsAsync());

        var confirmed = await EvidenceClient.ConfirmAsync(child.Client, id);

        Assert.Equal(HttpStatusCode.BadRequest, confirmed.StatusCode);
        Assert.Equal("upload_invalid", await CodeAsync(confirmed));
        Assert.False(await blob.ExistsAsync());
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM portfolio."Evidence" WHERE "Id" = '{id}'"""));
        Assert.Empty((await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Confirm_FileOfAnotherType_DeletesTheBlobAndReturns400()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]));
        var id = upload.GetProperty("evidenceId").GetGuid();
        Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100), "text/html")).StatusCode);
        var blob = BlobOf(assignmentId, id, await FamilyOfAsync(assignmentId));

        var confirmed = await EvidenceClient.ConfirmAsync(child.Client, id);

        Assert.Equal(HttpStatusCode.BadRequest, confirmed.StatusCode);
        Assert.False(await blob.ExistsAsync());
    }

    [Fact]
    public async Task Confirm_AlreadyConfirmed_Returns200AgainWithoutChangingAnything()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var id = await _evidence.AddAsync(child.Client, assignmentId, keys[0]);

        var again = await EvidenceClient.ConfirmAsync(child.Client, id);

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Single((await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Confirm_UnknownEvidence_Returns404()
    {
        var (child, _, _) = await StartAsync();

        var response = await EvidenceClient.ConfirmAsync(child.Client, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("evidence_not_found", await CodeAsync(response));
    }

    // ---- Validation and limits ----

    [Theory]
    [InlineData("Video", "image/jpeg", 100, "kind", "kind_invalid")]
    [InlineData("Photo", "image/png", 100, "contentType", "content_type_not_allowed")]
    [InlineData("Photo", "audio/webm", 100, "contentType", "content_type_not_allowed")]
    [InlineData("Audio", "image/jpeg", 100, "contentType", "content_type_not_allowed")]
    [InlineData("Photo", "image/jpeg", 0, "sizeBytes", "size_required")]
    [InlineData("Photo", "image/jpeg", (2 * _megabyte) + 1, "sizeBytes", "size_too_large")]
    [InlineData("Audio", "audio/mp4", (3 * _megabyte) + 1, "sizeBytes", "size_too_large")]
    public async Task UploadUrl_BreakingARule_Returns400WithFieldCodes(string kind, string contentType, long size, string field, string code)
    {
        var (child, assignmentId, keys) = await StartAsync();

        var response = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0], kind, contentType, size);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await FieldCodeAsync(response, field));
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM portfolio."Evidence" WHERE "AssignmentId" = '{assignmentId}'"""));
    }

    [Fact]
    public async Task UploadUrl_FourthPhoto_Returns409EvidenceLimit()
    {
        var (child, assignmentId, keys) = await StartAsync();
        for (var i = 0; i < 3; i++)
        {
            await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        }

        var response = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("evidence_limit", await CodeAsync(response));
    }

    [Fact]
    public async Task UploadUrl_ThirdVoiceNote_Returns409EvidenceLimitButAPhotoStillWorks()
    {
        var (child, assignmentId, keys) = await StartAsync();
        for (var i = 0; i < 2; i++)
        {
            await _evidence.AddAsync(child.Client, assignmentId, keys[0], "Audio", "audio/ogg");
        }

        var third = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0], "Audio", "audio/ogg");
        var photo = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        Assert.Equal("evidence_limit", await CodeAsync(third));
        Assert.Equal(HttpStatusCode.Created, photo.StatusCode);
    }

    [Fact]
    public async Task UploadUrl_PendingUploadsStillOpen_CountTowardTheLimit()
    {
        var (child, assignmentId, keys) = await StartAsync();
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0])).StatusCode);
        }

        var fourth = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.Conflict, fourth.StatusCode);
    }

    [Fact]
    public async Task UploadUrl_PendingUploadsOlderThanFifteenMinutes_AreIgnoredInTheCount()
    {
        var (child, assignmentId, keys) = await StartAsync();
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0])).StatusCode);
        }

        await _fixture.ExecuteAsync($"""UPDATE portfolio."Evidence" SET "CreatedAt" = "CreatedAt" - interval '16 minutes' WHERE "AssignmentId" = '{assignmentId}'""");
        var fourth = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.Created, fourth.StatusCode);
    }

    [Fact]
    public async Task Confirm_WhenTheMissionFilledUpMeanwhile_DeletesTheFileAndReturns409EvidenceLimit()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var uploads = new List<JsonElement>();
        for (var i = 0; i < 3; i++)
        {
            uploads.Add(await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0])));
        }

        // The first link ran out long ago, so it no longer counts and a fourth link can be given out.
        var slow = uploads[0].GetProperty("evidenceId").GetGuid();
        await _fixture.ExecuteAsync($"""UPDATE portfolio."Evidence" SET "CreatedAt" = "CreatedAt" - interval '16 minutes' WHERE "Id" = '{slow}'""");
        uploads.Add(await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0])));
        foreach (var upload in uploads)
        {
            Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100))).StatusCode);
        }

        foreach (var upload in uploads.Skip(1))
        {
            Assert.Equal(HttpStatusCode.OK, (await EvidenceClient.ConfirmAsync(child.Client, upload.GetProperty("evidenceId").GetGuid())).StatusCode);
        }

        var late = await EvidenceClient.ConfirmAsync(child.Client, slow);

        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Equal("evidence_limit", await CodeAsync(late));
        Assert.False(await BlobOf(assignmentId, slow, await FamilyOfAsync(assignmentId)).ExistsAsync());
        Assert.Equal(3, (await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Confirm_WhenTheProjectFinishedMeanwhile_DeletesTheFileAndRowAndReturns409MissionNotOpen()
    {
        var (child, assignmentId, keys) = await StartAsync();
        foreach (var key in keys[..^1])
        {
            await _evidence.AddAsync(child.Client, assignmentId, key);
            Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, key)).StatusCode);
        }

        var late = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[^1]));
        Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(late, EvidenceClient.Bytes(100))).StatusCode);
        await _evidence.AddAsync(child.Client, assignmentId, keys[^1]);
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, keys[^1])).StatusCode);

        var lateId = late.GetProperty("evidenceId").GetGuid();
        var response = await EvidenceClient.ConfirmAsync(child.Client, lateId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("mission_not_open", await CodeAsync(response));
        Assert.False(await BlobOf(assignmentId, lateId, await FamilyOfAsync(assignmentId)).ExistsAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await EvidenceClient.ConfirmAsync(child.Client, lateId)).StatusCode);
    }

    [Fact]
    public async Task Confirm_EvidenceDeletedMeanwhile_Returns404()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]));
        Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100))).StatusCode);
        var id = upload.GetProperty("evidenceId").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.DeleteAsync($"/evidence/{id}")).StatusCode);

        var response = await EvidenceClient.ConfirmAsync(child.Client, id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---- Which missions and whose ----

    [Fact]
    public async Task UploadUrl_MissionNotReachedYet_Returns409MissionNotOpen()
    {
        var (child, assignmentId, keys) = await StartAsync();

        var response = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[1]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("mission_not_open", await CodeAsync(response));
    }

    [Fact]
    public async Task UploadUrl_UnknownMissionOrAssignment_Returns404()
    {
        var (child, assignmentId, keys) = await StartAsync();

        var unknownMission = await _evidence.RequestUploadAsync(child.Client, assignmentId, "no-such-mission");
        var unknownAssignment = await _evidence.RequestUploadAsync(child.Client, Guid.NewGuid(), keys[0]);

        Assert.Equal(HttpStatusCode.NotFound, unknownMission.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownAssignment.StatusCode);
        Assert.Equal("mission_not_found", await CodeAsync(unknownMission));
    }

    [Fact]
    public async Task UploadUrl_AFinishedMissionOfAnActiveProject_StillAcceptsEvidence()
    {
        var (child, assignmentId, keys) = await StartAsync();
        await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, keys[0])).StatusCode);

        var response = await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Endpoints_AnotherChildInTheFamily_Return404()
    {
        var (owner, assignmentId, keys) = await StartAsync("Lwazi");
        var sibling = await _fixture.SiblingAsync(owner, "Thandi");
        var id = await _evidence.AddAsync(owner.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.NotFound, (await _evidence.RequestUploadAsync(sibling.Client, assignmentId, keys[0])).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await EvidenceClient.ConfirmAsync(sibling.Client, id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sibling.Client.DeleteAsync($"/evidence/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sibling.Client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sibling.Client.PutAsync($"/assignments/{assignmentId}/missions/{keys[0]}/reflection", new { text = "hi" })).StatusCode);
        Assert.Single((await ListAsync(owner.Client, assignmentId, keys[0])).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Endpoints_AnotherFamily_Return404()
    {
        var (owner, assignmentId, keys) = await StartAsync("Lwazi");
        var stranger = await _fixture.NewChildAsync("Lerato");
        var id = await _evidence.AddAsync(owner.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.NotFound, (await _evidence.RequestUploadAsync(stranger.Client, assignmentId, keys[0])).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await EvidenceClient.ConfirmAsync(stranger.Client, id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Client.DeleteAsync($"/evidence/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence")).StatusCode);
    }

    [Fact]
    public async Task Endpoints_NotAChild_Return401()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        var anonymous = _fixture.CreateClient();

        foreach (var client in new[] { parent, anonymous })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await _evidence.RequestUploadAsync(client, assignmentId, keys[0])).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await EvidenceClient.ConfirmAsync(client, Guid.NewGuid())).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"/evidence/{Guid.NewGuid()}")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/assignments/{assignmentId}/missions/{keys[0]}/evidence")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync($"/assignments/{assignmentId}/missions/{keys[0]}/reflection", new { text = "hi" })).StatusCode);
        }
    }

    // ---- The Finish rule ----

    [Fact]
    public async Task Complete_WithoutEvidence_Returns409EvidenceRequiredAndSavesNothing()
    {
        var (child, assignmentId, keys) = await StartAsync();

        var response = await CompleteAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("evidence_required", await CodeAsync(response));
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM missions."MissionProgress" WHERE "AssignmentId" = '{assignmentId}'"""));
    }

    [Fact]
    public async Task Complete_OnlyAPendingUpload_Returns409EvidenceRequired()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]));
        await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100)); // uploaded but never confirmed

        var response = await CompleteAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("evidence_required", await CodeAsync(response));
    }

    [Fact]
    public async Task Complete_WithAVoiceNoteOnly_Returns204()
    {
        var (child, assignmentId, keys) = await StartAsync();
        await _evidence.AddAsync(child.Client, assignmentId, keys[0], "Audio", "audio/mp4");

        var response = await CompleteAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Complete_LockedMissionWithoutEvidence_StillSaysMissionLocked()
    {
        var (child, assignmentId, keys) = await StartAsync();

        var response = await CompleteAsync(child.Client, assignmentId, keys[2]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("mission_locked", await CodeAsync(response));
    }

    [Fact]
    public async Task Complete_AlreadyFinishedMissionWhoseEvidenceIsGone_StillReturns204()
    {
        var (child, assignmentId, keys) = await StartAsync();
        await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        await CompleteAsync(child.Client, assignmentId, keys[0]);
        await _fixture.ExecuteAsync($"""DELETE FROM portfolio."Evidence" WHERE "AssignmentId" = '{assignmentId}'""");

        var again = await CompleteAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
    }

    // ---- Delete ----

    [Fact]
    public async Task Delete_OnTheCurrentMission_RemovesTheBlobAndTheRow()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var id = await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        var blob = BlobOf(assignmentId, id, await FamilyOfAsync(assignmentId));
        Assert.True(await blob.ExistsAsync());

        var response = await child.Client.DeleteAsync($"/evidence/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await blob.ExistsAsync());
        Assert.Empty((await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict, (await CompleteAsync(child.Client, assignmentId, keys[0])).StatusCode);
    }

    [Fact]
    public async Task Delete_TheLastItemOfAFinishedMission_Returns409EvidenceRequired()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var id = await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        await CompleteAsync(child.Client, assignmentId, keys[0]);

        var response = await child.Client.DeleteAsync($"/evidence/{id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("evidence_required", await CodeAsync(response));
        Assert.Single((await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Delete_OneOfTwoOnAFinishedMission_Returns204()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var first = await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        await _evidence.AddAsync(child.Client, assignmentId, keys[0], "Audio", "audio/ogg");
        await CompleteAsync(child.Client, assignmentId, keys[0]);

        var response = await child.Client.DeleteAsync($"/evidence/{first}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single((await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Delete_APendingUpload_Returns204EvenOnAFinishedMissionWithOneItem()
    {
        var (child, assignmentId, keys) = await StartAsync();
        await _evidence.AddAsync(child.Client, assignmentId, keys[0]);
        await CompleteAsync(child.Client, assignmentId, keys[0]);
        var pending = (await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]))).GetProperty("evidenceId").GetGuid();

        var response = await child.Client.DeleteAsync($"/evidence/{pending}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Unknown_Returns404()
    {
        var (child, _, _) = await StartAsync();

        var response = await child.Client.DeleteAsync($"/evidence/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WhenTheProjectIsComplete_Returns409MissionNotOpen()
    {
        var (child, assignmentId, keys) = await StartAsync();
        Guid last = default;
        foreach (var key in keys)
        {
            last = await _evidence.AddAsync(child.Client, assignmentId, key);
            Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, key)).StatusCode);
        }

        var response = await child.Client.DeleteAsync($"/evidence/{last}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("mission_not_open", await CodeAsync(response));
    }

    // ---- Reflection ----

    [Fact]
    public async Task Reflection_SavedThenEdited_IsReturnedWithTheEvidence()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var path = $"/assignments/{assignmentId}/missions/{keys[0]}/reflection";

        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PutAsync(path, new { text = "  The lemon turned the paper brown  " })).StatusCode);
        Assert.Equal("The lemon turned the paper brown", (await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("reflection").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PutAsync(path, new { text = "It smelled sweet" })).StatusCode);

        Assert.Equal("It smelled sweet", (await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("reflection").GetString());
        Assert.Equal(1L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM portfolio."Reflections" WHERE "AssignmentId" = '{assignmentId}'"""));
    }

    [Fact]
    public async Task Reflection_EmptyText_ClearsIt()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var path = $"/assignments/{assignmentId}/missions/{keys[0]}/reflection";
        await child.Client.PutAsync(path, new { text = "It was warm" });

        var response = await child.Client.PutAsync(path, new { text = "   " });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("reflection").ValueKind);
    }

    [Theory]
    [InlineData("call me on 0821234567", "reflection_personal_details")]
    [InlineData("I made 3 of them", "reflection_personal_details")]
    [InlineData("write to sipho@example.com", "reflection_personal_details")]
    [InlineData("see https://example.org/me", "reflection_personal_details")]
    [InlineData("look at www.mysite.co.za", "reflection_personal_details")]
    [InlineData("we made a campfire", "reflection_not_allowed")]
    public async Task Reflection_RefusedText_Returns400WithFieldCodeAndSavesNothing(string text, string code)
    {
        var (child, assignmentId, keys) = await StartAsync();

        var response = await child.Client.PutAsync($"/assignments/{assignmentId}/missions/{keys[0]}/reflection", new { text });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await FieldCodeAsync(response, "text"));
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM portfolio."Reflections" WHERE "AssignmentId" = '{assignmentId}'"""));
    }

    [Fact]
    public async Task Reflection_OverTwoHundredEightyCharacters_Returns400ReflectionTooLong()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var path = $"/assignments/{assignmentId}/missions/{keys[0]}/reflection";

        var tooLong = await child.Client.PutAsync(path, new { text = new string('a', 281) });
        var exact = await child.Client.PutAsync(path, new { text = new string('a', 280) });

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal("reflection_too_long", await FieldCodeAsync(tooLong, "text"));
        Assert.Equal(HttpStatusCode.NoContent, exact.StatusCode);
    }

    [Fact]
    public async Task Reflection_MissionNotReachedYet_Returns409MissionNotOpen()
    {
        var (child, assignmentId, keys) = await StartAsync();

        var response = await child.Client.PutAsync($"/assignments/{assignmentId}/missions/{keys[1]}/reflection", new { text = "hello" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("mission_not_open", await CodeAsync(response));
    }

    [Fact]
    public async Task Reflection_HarmlessText_Returns204()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var path = $"/assignments/{assignmentId}/missions/{keys[0]}/reflection";

        var plain = await child.Client.PutAsync(path, new { text = "My gran sorts her spice shelf" });

        Assert.Equal(HttpStatusCode.NoContent, plain.StatusCode);
    }

    // ---- Logs ----

    [Fact]
    public async Task Logs_AfterAnUploadAndARead_NeverContainALinkOrItsSignature()
    {
        var (child, assignmentId, keys) = await StartAsync();
        var upload = await CookieClient.ReadAsync(await _evidence.RequestUploadAsync(child.Client, assignmentId, keys[0]));
        var uploadUrl = upload.GetProperty("uploadUrl").GetString()!;
        await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(100));
        await EvidenceClient.ConfirmAsync(child.Client, upload.GetProperty("evidenceId").GetGuid());
        var readUrl = (await ListAsync(child.Client, assignmentId, keys[0])).GetProperty("items")[0].GetProperty("url").GetString()!;
        await child.Client.DeleteAsync($"/evidence/{upload.GetProperty("evidenceId").GetGuid()}");

        var signatures = new[] { uploadUrl, readUrl }.Select(u => System.Web.HttpUtility.ParseQueryString(new Uri(u).Query)["sig"]!).ToList();
        var lines = _fixture.Logs.Lines.Where(l => !l.Contains("DbCommand", StringComparison.Ordinal)).ToList();

        Assert.Contains(lines, l => l.Contains("upload started", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.Contains("sig=", StringComparison.Ordinal) || l.Contains("sv=", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => signatures.Any(s => l.Contains(s, StringComparison.Ordinal) || l.Contains(Uri.EscapeDataString(s), StringComparison.Ordinal)));
    }
}
