using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Families;

/// <summary>S5.2 (D-031): a parent downloads everything we hold about the family, or deletes the family. Two families share one database and one blob container.</summary>
public sealed class FamilyPrivacyTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private static readonly string[] _familyTables =
    [
        """families."Children" WHERE "FamilyId" = '{0}'""",
        """families."Adults" WHERE "FamilyId" = '{0}'""",
        """families."Families" WHERE "Id" = '{0}'""",
        """quests."QuestRequests" WHERE "FamilyId" = '{0}'""",
        """quests."Quests" WHERE "FamilyId" = '{0}'""",
        """quests."QuestRatings" WHERE "FamilyId" = '{0}'""",
        """missions."QuestAssignments" WHERE "FamilyId" = '{0}'""",
        """missions."MissionProgress" WHERE "FamilyId" = '{0}'""",
        """portfolio."Evidence" WHERE "FamilyId" = '{0}'""",
        """portfolio."Reflections" WHERE "FamilyId" = '{0}'""",
        """portfolio."MissionConfirmations" WHERE "FamilyId" = '{0}'""",
        """insights."UsageEvents" WHERE "FamilyId" = '{0}'""",
    ];

    private static readonly string[] _footballAndMusic = ["football", "music"];

    private readonly QuestRequestApiFixture _fixture = fixture;

    // Earlier tests leave jobs and library Quests behind. Retire the old ones so each test sees only what it made.
    public async Task InitializeAsync()
    {
        await _fixture.StartCleanAsync();
        await _fixture.ExecuteAsync("""UPDATE quests."Quests" SET "Status" = 'Rejected' WHERE "Status" = 'Approved'""");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static object DeleteBody(FamilyPrivacySeed seed, string? password = null, string confirmation = "DELETE") =>
        new { password = password ?? seed.Child.Password, confirmation };

    private async Task<Dictionary<string, long>> RowsAsync(Guid familyId)
    {
        var counts = new Dictionary<string, long>();
        foreach (var template in _familyTables)
        {
            var table = string.Format(System.Globalization.CultureInfo.InvariantCulture, template, familyId);
            counts[template.Split(' ')[0]] = await _fixture.ScalarAsync<long>($"SELECT COUNT(*) FROM {table}");
        }

        return counts;
    }

    private async Task<long> TotalRowsAsync(Guid familyId) => (await RowsAsync(familyId)).Values.Sum();

    private async Task<int> BlobsOfAsync(Guid familyId)
    {
        var container = new BlobServiceClient(_fixture.BlobConnectionString).GetBlobContainerClient("evidence");
        var count = 0;
        await foreach (var blob in container.GetBlobsAsync(BlobTraits.None, BlobStates.None, $"{familyId:D}/", CancellationToken.None))
        {
            Assert.StartsWith($"{familyId:D}/", blob.Name, StringComparison.Ordinal);
            count++;
        }

        return count;
    }

    private static async Task<(JsonElement Family, Dictionary<string, byte[]> Files, string AllText)> ReadZipAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var zip = new ZipArchive(new MemoryStream(await response.Content.ReadAsByteArrayAsync()), ZipArchiveMode.Read);
        var files = new Dictionary<string, byte[]>();
        foreach (var entry in zip.Entries)
        {
            using var stream = entry.Open();
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            files[entry.FullName] = copy.ToArray();
        }

        var json = Encoding.UTF8.GetString(files["family.json"]);
        return (JsonDocument.Parse(json).RootElement, files, json + "\n" + string.Join('\n', files.Keys));
    }

    private async Task<(FamilyPrivacySeed A, FamilyPrivacySeed B)> TwoFamiliesAsync()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var b = await FamilyPrivacySeed.CreateCopyOfAsync(_fixture, "Bongani", a.QuestId, 77);
        return (a, b);
    }

    [Fact]
    public async Task OpenApi_Always_DescribesTheExportAndDeleteEndpoints()
    {
        var response = await _fixture.CreateClient().GetAsync("/openapi/v1.json");
        var document = await CookieClient.ReadAsync(response);

        var paths = document.GetProperty("paths");
        var export = paths.GetProperty("/families/me/export").GetProperty("get");
        Assert.Equal("ExportFamily", export.GetProperty("operationId").GetString());
        Assert.True(export.GetProperty("responses").GetProperty("200").GetProperty("content").TryGetProperty("application/zip", out _));
        Assert.True(export.GetProperty("responses").TryGetProperty("429", out _));
        var delete = paths.GetProperty("/families/me/delete").GetProperty("post");
        Assert.Equal("DeleteFamily", delete.GetProperty("operationId").GetString());
        Assert.True(delete.GetProperty("responses").TryGetProperty("204", out _));
        Assert.True(delete.GetProperty("responses").TryGetProperty("400", out _));
        Assert.True(delete.GetProperty("responses").TryGetProperty("429", out _));
        var body = delete.GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("schema").GetRawText();
        Assert.Contains("DeleteFamilyRequest", body, StringComparison.Ordinal);
        var request = document.GetProperty("components").GetProperty("schemas").GetProperty("DeleteFamilyRequest").GetProperty("properties");
        Assert.True(request.TryGetProperty("password", out _));
        Assert.True(request.TryGetProperty("confirmation", out _));
    }

    // ---- Export ----

    [Fact]
    public async Task Export_FamilyA_HoldsAllOfAAndNothingOfB()
    {
        var (a, b) = await TwoFamiliesAsync();
        var parent = await a.ParentAsync(_fixture);

        var response = await parent.GetAsync("/families/me/export");

        Assert.Equal("application/zip", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"nextgen-minds-family-{_fixture.Clock.GetUtcNow():yyyy-MM-dd}.zip", response.Content.Headers.ContentDisposition?.FileName);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var (family, files, all) = await ReadZipAsync(response);

        Assert.Equal(1, family.GetProperty("exportVersion").GetInt32());
        Assert.True(family.TryGetProperty("exportedAt", out _));
        var adult = Assert.Single(family.GetProperty("adults").EnumerateArray());
        Assert.Equal(a.Child.Email, adult.GetProperty("email").GetString());
        Assert.Equal("Parent", adult.GetProperty("displayName").GetString());
        Assert.False(string.IsNullOrEmpty(adult.GetProperty("consentVersion").GetString()));
        Assert.True(adult.TryGetProperty("consentGivenAt", out _));
        Assert.True(family.GetProperty("family").TryGetProperty("createdAt", out _));

        var child = Assert.Single(family.GetProperty("children").EnumerateArray());
        Assert.Equal(a.Child.ChildId, child.GetProperty("id").GetGuid());
        Assert.Equal("Aiko", child.GetProperty("displayName").GetString());
        Assert.Equal("create", child.GetProperty("avatar").GetString());
        Assert.Equal("9-10", child.GetProperty("ageBand").GetString());

        var requests = child.GetProperty("questRequests").EnumerateArray().ToList();
        Assert.Equal(2, requests.Count);
        var noticed = Assert.Single(requests, r => r.GetProperty("noticedText").ValueKind == JsonValueKind.String);
        Assert.Equal(a.NoticedText, noticed.GetProperty("noticedText").GetString());
        Assert.Equal(6, noticed.GetProperty("sessions").GetInt32());
        Assert.Equal(45, noticed.GetProperty("minutesPerSession").GetInt32());
        Assert.Equal("music", Assert.Single(noticed.GetProperty("interests").EnumerateArray()).GetString());

        var quest = child.GetProperty("quests").EnumerateArray().Single(q => q.GetProperty("id").GetGuid() == a.QuestId);
        Assert.Equal("Approved", quest.GetProperty("status").GetString());
        Assert.False(quest.GetProperty("isLibraryCopy").GetBoolean());
        Assert.Equal(JsonValueKind.Object, quest.GetProperty("content").ValueKind);
        Assert.True(quest.GetProperty("content").GetProperty("missions").GetArrayLength() >= 5);

        var assignment = Assert.Single(child.GetProperty("assignments").EnumerateArray());
        Assert.Equal(a.AssignmentId, assignment.GetProperty("id").GetGuid());
        Assert.Equal("Completed", assignment.GetProperty("status").GetString());
        Assert.Equal(a.MissionKeys[0], Assert.Single(assignment.GetProperty("finishedMissions").EnumerateArray()).GetProperty("missionKey").GetString());

        Assert.Equal(a.ReflectionText, Assert.Single(child.GetProperty("reflections").EnumerateArray()).GetProperty("text").GetString());
        Assert.Equal(a.MissionKeys[0], Assert.Single(child.GetProperty("missionConfirmations").EnumerateArray()).GetProperty("missionKey").GetString());

        var evidence = child.GetProperty("evidence").EnumerateArray().ToList();
        Assert.Equal(2, evidence.Count);
        var photoEntry = evidence.Single(e => e.GetProperty("kind").GetString() == "Photo");
        var audioEntry = evidence.Single(e => e.GetProperty("kind").GetString() == "Audio");
        Assert.Equal(a.PhotoId, photoEntry.GetProperty("id").GetGuid());
        Assert.Matches(@"^evidence/aiko/[a-z0-9-]+/[a-z0-9-]+-1\.jpg$", photoEntry.GetProperty("file").GetString()!);
        Assert.Matches(@"^evidence/aiko/[a-z0-9-]+/[a-z0-9-]+-2\.webm$", audioEntry.GetProperty("file").GetString()!);
        Assert.Equal(a.Photo, files[photoEntry.GetProperty("file").GetString()!]);
        Assert.Equal(a.Audio, files[audioEntry.GetProperty("file").GetString()!]);
        Assert.Equal(3, files.Count); // family.json and the two files

        var rating = Assert.Single(family.GetProperty("ratings").EnumerateArray());
        Assert.Equal(5, rating.GetProperty("stars").GetInt32());
        Assert.Equal(a.RatingComment, rating.GetProperty("comment").GetString());
        Assert.Equal(0, family.GetProperty("missingFiles").GetArrayLength());

        // Nothing of the other family, and nothing that is a secret, a lock state or a way into storage.
        foreach (var other in new[] { b.Child.Email, "Bongani", b.NoticedText, b.ReflectionText, b.RatingComment, b.FamilyId.ToString(), b.Child.ChildId.ToString(), b.QuestId.ToString(), b.AssignmentId.ToString() })
        {
            Assert.DoesNotContain(other, all, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var forbidden in new[] { "pinHash", "passwordHash", "securityStamp", "failedPinAttempts", "pinLockedUntil", "blobName", "sig=", "devstoreaccount1", "127.0.0.1", a.FamilyId.ToString(), "ratedQuestId", "librarySourceQuestId" })
        {
            Assert.DoesNotContain(forbidden, all, StringComparison.OrdinalIgnoreCase);
        }

        Assert.DoesNotContain(a.Child.Password, all, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_ACopyOfAnotherFamilysQuest_IsMarkedACopyAndNamesNoOriginal()
    {
        var (a, b) = await TwoFamiliesAsync();
        var parent = await b.ParentAsync(_fixture);

        var (family, _, all) = await ReadZipAsync(await parent.GetAsync("/families/me/export"));

        var quest = family.GetProperty("children")[0].GetProperty("quests").EnumerateArray().Single(q => q.GetProperty("id").GetGuid() == b.QuestId);
        Assert.True(quest.GetProperty("isLibraryCopy").GetBoolean());
        Assert.DoesNotContain(a.QuestId.ToString(), all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(a.Child.Email, all, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Export_AFileIsGoneFromStorage_IsSkippedAndListedAsMissing()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var blob = new BlobServiceClient(_fixture.BlobConnectionString).GetBlobContainerClient("evidence")
            .GetBlobClient($"{a.FamilyId:D}/{a.AssignmentId:D}/{a.AudioId:D}");
        Assert.True((await blob.DeleteIfExistsAsync()).Value);
        var parent = await a.ParentAsync(_fixture);

        var (family, files, _) = await ReadZipAsync(await parent.GetAsync("/families/me/export"));

        Assert.Equal(2, files.Count); // family.json and the photo
        var missing = Assert.Single(family.GetProperty("missingFiles").EnumerateArray()).GetString()!;
        Assert.EndsWith("-2.webm", missing, StringComparison.Ordinal);
        var audio = family.GetProperty("children")[0].GetProperty("evidence").EnumerateArray().Single(e => e.GetProperty("kind").GetString() == "Audio");
        Assert.Equal(JsonValueKind.Null, audio.GetProperty("file").ValueKind);
    }

    [Fact]
    public async Task Export_NotSignedIn_Returns401()
    {
        var response = await _fixture.CreateClient().GetAsync("/families/me/export");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Export_ChildSessionAndKidMode_Returns403()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);

        var response = await a.Child.Client.GetAsync("/families/me/export");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ---- Delete ----

    [Fact]
    public async Task Delete_FamilyA_RemovesEveryRowAndFileOfAAndKeepsB()
    {
        var (a, b) = await TwoFamiliesAsync();
        var third = await _fixture.NewChildAsync("Cleo");
        var offered = await third.Client.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody(_footballAndMusic));
        Assert.Equal(HttpStatusCode.OK, offered.StatusCode); // before: the library offers A's original
        Assert.Equal(a.QuestId, (await CookieClient.ReadAsync(offered)).GetProperty("libraryQuestId").GetGuid());

        var aBefore = await RowsAsync(a.FamilyId);
        var bBefore = await RowsAsync(b.FamilyId);
        Assert.All(aBefore.Values, count => Assert.True(count > 0));
        Assert.Equal(2, await BlobsOfAsync(a.FamilyId));
        Assert.Equal(2, await BlobsOfAsync(b.FamilyId));
        var aiLogs = await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."AiCallLogs" """);
        Assert.True(aiLogs > 0);
        var parent = await a.ParentAsync(_fixture);

        var response = await parent.PostAsync("/families/me/delete", DeleteBody(a));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));
        Assert.Equal(0, await BlobsOfAsync(a.FamilyId));
        Assert.Equal(bBefore, await RowsAsync(b.FamilyId));
        Assert.Equal(2, await BlobsOfAsync(b.FamilyId));
        Assert.Equal(aiLogs, await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."AiCallLogs" """));
        Assert.Equal(0, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM families."AdultClaims" c JOIN families."Adults" a ON a."Id" = c."UserId" WHERE a."FamilyId" = '{a.FamilyId}'"""));

        // B keeps its own copy of A's Quest, and the rating it gave it.
        var copy = await _fixture.ScalarAsync<Guid>($"""SELECT "LibrarySourceQuestId" FROM quests."Quests" WHERE "Id" = '{b.QuestId}'""");
        Assert.Equal(a.QuestId, copy);
        Assert.Equal(1, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRatings" WHERE "FamilyId" = '{b.FamilyId}' AND "QuestId" = '{b.QuestId}' AND "RatedQuestId" = '{a.QuestId}' AND "Stars" = 4"""));
        var bParent = await b.ParentAsync(_fixture);
        Assert.Equal(HttpStatusCode.OK, (await bParent.GetAsync("/parent/ratings")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await b.Child.Client.GetAsync($"/assignments/{b.AssignmentId}")).StatusCode);

        // The library no longer offers A's original.
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await third.Client.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody(_footballAndMusic))).StatusCode);

        // The deleting browser was signed out and the cookies were cleared.
        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.GetAsync("/auth/me")).StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("ngm.adult=;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Delete_AfterwardsTheOldEmailCannotSignInAndCanSignUpAgain()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        var signIn = await _fixture.CreateClient().PostAsync("/auth/signin", new { email = a.Child.Email, password = a.Child.Password });
        var signUp = await _fixture.CreateClient().PostAsync("/auth/signup", new { name = "Parent", email = a.Child.Email, password = a.Child.Password, consent = true });

        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.Created, signUp.StatusCode);
        var again = (await CookieClient.ReadAsync(signUp)).GetProperty("familyId").GetGuid();
        Assert.NotEqual(a.FamilyId, again);
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));
    }

    [Fact]
    public async Task Delete_ACopiedAdultCookie_IsRefusedOnceTheRecheckIntervalHasPassed()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);
        var copy = _fixture.CreateClient();
        copy.Set("ngm.adult", parent.Cookies["ngm.adult"]);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        _fixture.Clock.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.GetAsync("/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.PostAsync("/children", new { displayName = "Zed", avatar = "create", ageBand = "9-10", pin = "2486" })).StatusCode);
    }

    [Fact]
    public async Task SignOut_ACopiedAdultCookie_IsRefusedOnceTheRecheckIntervalHasPassed()
    {
        var (parent, _, _) = await _fixture.SignUpParentAsync();
        var copy = _fixture.CreateClient();
        copy.Set("ngm.adult", parent.Cookies["ngm.adult"]);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/auth/signout")).StatusCode);

        _fixture.Clock.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Delete_AfterwardsTheOldChildAndKidModeCookiesAreRefusedNeverA500()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);
        var oldBrowser = a.Child.Client; // adult, child-session and kid-mode cookies, as a child's tablet holds them
        Assert.Contains(oldBrowser.Cookies.Keys, name => name.Contains("child", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        string[] urls =
        [
            "/auth/child-session",
            "/me/portfolio",
            "/me/portfolio.pdf",
            $"/assignments/{a.AssignmentId}",
            $"/assignments/{a.AssignmentId}/missions/{a.MissionKeys[0]}/evidence",
            $"/quest-requests/{a.NoticedRequestId}",
        ];
        foreach (var url in urls)
        {
            var response = await oldBrowser.GetAsync(url);
            Assert.True(
                response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
                $"{url} answered {(int)response.StatusCode}");
        }

        // The adult cookie itself is only rechecked every 30 minutes (Identity's default, S1.1), so a copy of it on another
        // device can still be "signed in" for a while. It holds a family that no longer exists, so it sees nothing.
        var choices = await oldBrowser.GetAsync("/auth/child-session/choices");
        Assert.True(choices.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden || (await CookieClient.ReadAsync(choices)).GetArrayLength() == 0);

        // Only the child cookie (no adult cookie): the child policy needs both.
        var childOnly = _fixture.CreateClient();
        foreach (var (name, value) in oldBrowser.Cookies.Where(c => !c.Key.Equals("ngm.adult", StringComparison.Ordinal)))
        {
            childOnly.Set(name, value);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await childOnly.GetAsync("/auth/child-session")).StatusCode);

        // Adult and kid-mode cookies without the child cookie: kid mode still locks adult-only pages, it never opens them.
        var kidMode = _fixture.CreateClient();
        foreach (var (name, value) in oldBrowser.Cookies.Where(c => !c.Key.Contains("child", StringComparison.OrdinalIgnoreCase)))
        {
            kidMode.Set(name, value);
        }

        Assert.NotEqual(HttpStatusCode.OK, (await kidMode.GetAsync("/families/me/export")).StatusCode);
        Assert.True((int)(await kidMode.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode < 500);
    }

    // QA defect (S5.2): inside the one-minute D-032 window a child browser that still holds both cookies can create a Quest request
    // for the deleted family (202), and the worker then makes a Quest and a usage event for it: rows nobody can delete or export.
    // FamilyMustExistInterceptor refuses any save that adds rows for a family that is gone, so the request is refused with 401.
    [Fact]
    public async Task Delete_AStaleChildBrowserInsideTheRecheckWindow_CannotCreateNewRowsForTheDeletedFamily()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        var response = await a.Child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football"], "stale noticed text"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("family_gone", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        await Task.Delay(500); // let a worker that was wrongly queued finish
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));
    }

    [Fact]
    public async Task Delete_AStaleAdultCookieAddingAChildInsideTheRecheckWindow_Returns401AndCreatesNothing()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);
        var copy = _fixture.CreateClient();
        copy.Set("ngm.adult", parent.Cookies["ngm.adult"]);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        // No clock advance: the copy still passes the cookie recheck, so only the save guard stands in the way.
        var response = await copy.PostAsync("/children", new { displayName = "Zed", avatar = "create", ageBand = "9-10", pin = "2486" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("family_gone", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));
    }

[Fact]
    public async Task Delete_AStaleChildBrowserRequestingAnEvidenceLinkInsideTheRecheckWindow_IsRefusedAndCreatesNothing()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        var response = await new Portfolio.EvidenceClient(_fixture).RequestUploadAsync(a.Child.Client, a.AssignmentId, a.MissionKeys[0]);

        Assert.True((int)response.StatusCode is 401 or 404, $"answered {(int)response.StatusCode}");
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));
    }

    [Fact]
    public async Task Delete_AStaleChildBrowserConfirmingAnUploadStartedBeforeTheDelete_IsRefusedAndCreatesNothing()
    {
        var child = await _fixture.NewChildAsync("Aiko");
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var lookup = await child.Client.GetAsync($"/assignments/{assignmentId}");
        var key = (await CookieClient.ReadAsync(lookup)).GetProperty("missions").EnumerateArray().First().GetProperty("key").GetString()!;
        var familyId = await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM families."Children" WHERE "Id" = '{child.ChildId}'""");
        var evidence = new Portfolio.EvidenceClient(_fixture);
        var requested = await evidence.RequestUploadAsync(child.Client, assignmentId, key);
        Assert.Equal(HttpStatusCode.Created, requested.StatusCode);
        var upload = await CookieClient.ReadAsync(requested);
        Assert.Equal(HttpStatusCode.Created, (await Portfolio.EvidenceClient.PutAsync(upload, Portfolio.EvidenceClient.Bytes(1500))).StatusCode);
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", new { password = child.Password, confirmation = "DELETE" })).StatusCode);

        var response = await Portfolio.EvidenceClient.ConfirmAsync(child.Client, upload.GetProperty("evidenceId").GetGuid());

        Assert.True((int)response.StatusCode is 401 or 404, $"answered {(int)response.StatusCode}");
        Assert.Equal(0, await TotalRowsAsync(familyId));
    }

    [Fact]
    public async Task Delete_WhileAQuestIsBeingGenerated_LeavesNoRowsAndTheWorkerKeepsWorking()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _fixture.Generator.Behavior = async request =>
        {
            started.TrySetResult();
            await release.Task;
            return await _fixture.Generator.Default(request);
        };
        var accepted = await a.Child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football"], "mid generation text"));
        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var parent = await a.ParentAsync(_fixture);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        release.SetResult();
        await Task.Delay(1500); // let the worker reach its save
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));

        // The worker is still alive: another family gets a Quest generated.
        _fixture.Generator.Behavior = null;
        var b = await _fixture.NewChildAsync("Bongani");
        var next = await b.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football"]));
        Assert.Equal(HttpStatusCode.Accepted, next.StatusCode);
        await QuestRequestApiFixture.WaitUntilFinishedAsync(b.Client, (await CookieClient.ReadAsync(next)).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task SignUp_StillCreatesAFamilyAndItsAdultInOneSave()
    {
        var response = await _fixture.CreateClient().PostAsync("/auth/signup", new { name = "Parent", email = $"guard-{Guid.NewGuid():N}@example.com", password = "a long enough pass", consent = true });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("wrong password", "DELETE", "password", "password_incorrect")]
    [InlineData("", "DELETE", "password", "password_incorrect")]
    [InlineData(null, "delete", "confirmation", "confirmation_mismatch")]
    [InlineData(null, "", "confirmation", "confirmation_mismatch")]
    [InlineData(null, "DELETE ME", "confirmation", "confirmation_mismatch")]
    public async Task Delete_WrongPasswordOrWord_Returns400WithAFieldCodeAndDeletesNothing(string? password, string confirmation, string field, string code)
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var before = await RowsAsync(a.FamilyId);
        var parent = await a.ParentAsync(_fixture);

        var response = await parent.PostAsync("/families/me/delete", new { password = password ?? a.Child.Password, confirmation });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal(code, body.GetProperty("fieldCodes").GetProperty(field).GetString());
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
        Assert.Equal(before, await RowsAsync(a.FamilyId));
        Assert.Equal(2, await BlobsOfAsync(a.FamilyId));
        Assert.Equal(HttpStatusCode.OK, (await parent.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Delete_BothWrong_ReportsBothFieldsAndDeletesNothing()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var before = await RowsAsync(a.FamilyId);
        var parent = await a.ParentAsync(_fixture);

        var response = await parent.PostAsync("/families/me/delete", new { password = "nope nope nope", confirmation = "no" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes");
        Assert.Equal("password_incorrect", codes.GetProperty("password").GetString());
        Assert.Equal("confirmation_mismatch", codes.GetProperty("confirmation").GetString());
        Assert.Equal(before, await RowsAsync(a.FamilyId));
    }

    [Fact]
    public async Task Delete_ManyWrongPasswords_LocksTheAccountLikeSignInAndDeletesNothing()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);
        for (var attempt = 0; attempt < 4; attempt++)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await parent.PostAsync("/families/me/delete", DeleteBody(a, "wrong wrong wrong"))).StatusCode);
        }

        // The fifth wrong try locks the account (five is the sign-in limit too); now even the right password is refused.
        Assert.Equal(HttpStatusCode.Locked, (await parent.PostAsync("/families/me/delete", DeleteBody(a, "wrong wrong wrong"))).StatusCode);
        var locked = await parent.PostAsync("/families/me/delete", DeleteBody(a));

        Assert.Equal(HttpStatusCode.Locked, locked.StatusCode);
        Assert.Equal("locked_out", (await CookieClient.ReadAsync(locked)).GetProperty("code").GetString());
        Assert.Equal(1, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM families."Families" WHERE "Id" = '{a.FamilyId}'"""));
    }

    [Fact]
    public async Task Delete_NotSignedIn_Returns401()
    {
        var response = await _fixture.CreateClient().PostAsync("/families/me/delete", new { password = "x", confirmation = "DELETE" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Delete_FromAChildSessionOrKidMode_Returns403AndDeletesNothing()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var before = await RowsAsync(a.FamilyId);

        var response = await a.Child.Client.PostAsync("/families/me/delete", DeleteBody(a));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await RowsAsync(a.FamilyId));
    }

    [Fact]
    public async Task Delete_ARowDeleteFailsAfterTheFilesWereRemoved_LeavesAFamilyThatCanBeDeletedAgain()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var before = await RowsAsync(a.FamilyId);
        var parent = await a.ParentAsync(_fixture);
        await _fixture.ExecuteAsync("""
            CREATE OR REPLACE FUNCTION families.block_family_delete() RETURNS trigger AS $$
            BEGIN RAISE EXCEPTION 'simulated failure'; END; $$ LANGUAGE plpgsql;
            CREATE TRIGGER block_family_delete BEFORE DELETE ON families."Families"
            FOR EACH ROW EXECUTE FUNCTION families.block_family_delete();
            """);
        try
        {
            var failed = await parent.PostAsync("/families/me/delete", DeleteBody(a));

            Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
            Assert.Equal("application/problem+json", failed.Content.Headers.ContentType?.MediaType);
            Assert.DoesNotContain("simulated", await failed.Content.ReadAsStringAsync(), StringComparison.Ordinal);
            Assert.Equal(0, await BlobsOfAsync(a.FamilyId)); // the files went first
            Assert.Equal(before, await RowsAsync(a.FamilyId)); // the rows all stayed: one transaction
            Assert.Equal(HttpStatusCode.OK, (await parent.GetAsync("/auth/me")).StatusCode);
        }
        finally
        {
            await _fixture.ExecuteAsync("""DROP TRIGGER block_family_delete ON families."Families"; DROP FUNCTION families.block_family_delete();""");
        }

        var retried = await parent.PostAsync("/families/me/delete", DeleteBody(a));

        Assert.Equal(HttpStatusCode.NoContent, retried.StatusCode);
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));
    }

    [Fact]
    public async Task Delete_ALaterRetryAfterTheFilesAreAlreadyGone_Succeeds()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var container = new BlobServiceClient(_fixture.BlobConnectionString).GetBlobContainerClient("evidence");
        await foreach (var blob in container.GetBlobsAsync(BlobTraits.None, BlobStates.None, $"{a.FamilyId:D}/", CancellationToken.None))
        {
            await container.GetBlobClient(blob.Name).DeleteIfExistsAsync();
        }

        var parent = await a.ParentAsync(_fixture);

        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);
        Assert.Equal(0, await TotalRowsAsync(a.FamilyId));
    }

    [Fact]
    public async Task Delete_WhileAQuestJobIsRunning_TheWorkerStoresNothingAndKeepsWorking()
    {
        var child = await _fixture.NewChildAsync("Aiko");
        var familyId = await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM families."Children" WHERE "Id" = '{child.ChildId}'""");
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _fixture.Generator.Behavior = async request =>
        {
            started.TrySetResult();
            await release.Task;
            return await _fixture.Generator.Default(request);
        };

        try
        {
            var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football"]));
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
            var requestId = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
            await started.Task.WaitAsync(TimeSpan.FromSeconds(30));

            var parent = _fixture.CreateClient();
            (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", new { password = child.Password, confirmation = "DELETE" })).StatusCode);
            release.SetResult();

            var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
            while (!_fixture.Logs.Lines.Any(line => line.Contains($"Quest request {requestId} no longer exists", StringComparison.Ordinal)))
            {
                Assert.True(DateTimeOffset.UtcNow < deadline, "The worker never noted that the request was gone.");
                await Task.Delay(50);
            }

            Assert.DoesNotContain(_fixture.Logs.Lines, line => line.Contains($"Quest request {requestId} crashed", StringComparison.Ordinal));
            Assert.Equal(0, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "FamilyId" = '{familyId}'"""));
            Assert.Equal(0, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}'"""));
            Assert.Equal(0, await TotalRowsAsync(familyId));
        }
        finally
        {
            release.TrySetResult();
            _fixture.Generator.Reset();
        }

        // The worker is still alive: the next family's request is made as usual.
        var next = await _fixture.NewChildAsync("Bongani");
        var again = await next.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football"]));
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(next.Client, (await CookieClient.ReadAsync(again)).GetProperty("id").GetGuid());
        Assert.Equal("Ready", done.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Delete_LogsOnlyIdsAndCounts()
    {
        var a = await FamilyPrivacySeed.CreateOriginalAsync(_fixture, "Aiko", 41);
        var parent = await a.ParentAsync(_fixture);

        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync("/families/me/delete", DeleteBody(a))).StatusCode);

        var line = Assert.Single(_fixture.Logs.Lines, l => l.Contains($"Family {a.FamilyId} deleted:", StringComparison.Ordinal));
        Assert.Matches(@"deleted: \d+ rows, 2 files", line);
        var ours = _fixture.Logs.Lines.Where(l => l.Contains(a.FamilyId.ToString(), StringComparison.Ordinal)).ToList();
        foreach (var secret in new[] { a.Child.Email, a.Child.Password, "Aiko", a.NoticedText, a.ReflectionText, a.RatingComment })
        {
            Assert.DoesNotContain(ours, l => l.Contains(secret, StringComparison.OrdinalIgnoreCase));
        }

        Assert.Equal(0, await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."UsageEvents" WHERE "Kind" ILIKE '%Deleted%'"""));
    }
}
