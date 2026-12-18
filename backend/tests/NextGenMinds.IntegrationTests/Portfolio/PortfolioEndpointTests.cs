using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;
using QuestPDF.Helpers;

namespace NextGenMinds.IntegrationTests.Portfolio;

public sealed class PortfolioEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private static readonly HttpClient _storage = new();

    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<List<string>> MissionKeysAsync(CookieClient client, Guid assignmentId)
    {
        var response = await client.GetAsync($"/assignments/{assignmentId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await CookieClient.ReadAsync(response)).GetProperty("missions").EnumerateArray().Select(m => m.GetProperty("key").GetString()!)];
    }

    /// <summary>Adds a real JPEG to the mission and finishes it, as the child does.</summary>
    private async Task FinishAsync(QuestRequestApiFixture.ChildLogin child, Guid assignmentId, string key, byte[]? photo = null)
    {
        await _evidence.AddAsync(child.Client, assignmentId, key, bytes: photo ?? Placeholders.Image(160, 120));
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/assignments/{assignmentId}/missions/{key}/complete")).StatusCode);
    }

    private async Task<(Guid AssignmentId, List<string> Keys)> FinishedQuestAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var keys = await MissionKeysAsync(child.Client, assignmentId);
        foreach (var key in keys)
        {
            await FinishAsync(child, assignmentId, key);
        }

        return (assignmentId, keys);
    }

    private async Task<CookieClient> ParentOfAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        return parent;
    }

    private static async Task<JsonElement> ReadOkAsync(CookieClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await CookieClient.ReadAsync(response);
    }

    private static void AssertPdf(byte[] bytes)
    {
        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
    }

    // ---- the page ----

    [Fact]
    public async Task MyPortfolio_NothingYet_HasLevelsAndNoProjects()
    {
        var child = await _fixture.NewChildAsync("Sipho");

        var portfolio = await ReadOkAsync(child.Client, "/me/portfolio");

        Assert.Equal("Sipho", portfolio.GetProperty("childName").GetString());
        Assert.Equal(4, portfolio.GetProperty("pillars").GetArrayLength());
        Assert.Equal(0, portfolio.GetProperty("badges").GetArrayLength());
        Assert.Equal(0, portfolio.GetProperty("projects").GetArrayLength());
    }

    [Fact]
    public async Task MyPortfolio_FinishedQuestWithEvidenceEverywhere_ShowsFinishedStampCoverAndAllFivePillars()
    {
        var child = await _fixture.NewChildAsync("Sipho");
        var (assignmentId, keys) = await FinishedQuestAsync(child);

        var portfolio = await ReadOkAsync(child.Client, "/me/portfolio");

        var card = Assert.Single(portfolio.GetProperty("projects").EnumerateArray());
        Assert.Equal(assignmentId, card.GetProperty("assignmentId").GetGuid());
        Assert.Equal("Finished", card.GetProperty("status").GetString());
        Assert.Equal(keys.Count, card.GetProperty("missionsDone").GetInt32());
        Assert.Equal(keys.Count, card.GetProperty("missionsTotal").GetInt32());
        Assert.True(card.GetProperty("hasStamp").GetBoolean());
        Assert.Equal(
            ["Create", "Discover", "Engineer", "Build", "Show"],
            card.GetProperty("pillarsWithEvidence").EnumerateArray().Select(p => p.GetString()));
        Assert.Contains(portfolio.GetProperty("badges").EnumerateArray(), b => b.GetProperty("key").GetString() == $"quest-stamp-{assignmentId:D}");

        var cover = await _storage.GetAsync(card.GetProperty("cover").GetProperty("url").GetString());
        Assert.Equal(HttpStatusCode.OK, cover.StatusCode);
        Assert.NotEmpty(await cover.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task MyPortfolio_UnfinishedQuest_IsInProgressWithItsCountAndNoStamp()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var keys = await MissionKeysAsync(child.Client, assignmentId);
        await FinishAsync(child, assignmentId, keys[0]);

        var card = Assert.Single((await ReadOkAsync(child.Client, "/me/portfolio")).GetProperty("projects").EnumerateArray());

        Assert.Equal("InProgress", card.GetProperty("status").GetString());
        Assert.Equal(1, card.GetProperty("missionsDone").GetInt32());
        Assert.Equal(keys.Count, card.GetProperty("missionsTotal").GetInt32());
        Assert.False(card.GetProperty("hasStamp").GetBoolean());
        Assert.Single(card.GetProperty("pillarsWithEvidence").EnumerateArray());
    }

    [Fact]
    public async Task MyPortfolio_ProjectWithNoEvidence_HasNoCover()
    {
        var child = await _fixture.NewChildAsync();
        await _fixture.NewAssignmentAsync(child);

        var card = Assert.Single((await ReadOkAsync(child.Client, "/me/portfolio")).GetProperty("projects").EnumerateArray());

        Assert.Equal(JsonValueKind.Null, card.GetProperty("cover").ValueKind);
        Assert.Equal(0, card.GetProperty("pillarsWithEvidence").GetArrayLength());
        Assert.Equal(0, card.GetProperty("missionsDone").GetInt32());
    }

    [Fact]
    public async Task MyPortfolio_Sibling_NeverSeesTheOtherChildsProjects()
    {
        var first = await _fixture.NewChildAsync("Lwazi");
        var second = await _fixture.SiblingAsync(first, "Thandi");
        await _fixture.NewAssignmentAsync(first);

        var portfolio = await ReadOkAsync(second.Client, "/me/portfolio");

        Assert.Equal("Thandi", portfolio.GetProperty("childName").GetString());
        Assert.Equal(0, portfolio.GetProperty("projects").GetArrayLength());
    }

    // ---- the PDF ----

    [Fact]
    public async Task MyPortfolioPdf_FinishedQuest_IsAnAttachmentThatIsNeverCachedAndEmbedsThePhotos()
    {
        var child = await _fixture.NewChildAsync("Sipho");
        var (_, keys) = await FinishedQuestAsync(child);

        var response = await child.Client.GetAsync("/me/portfolio.pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        var today = _fixture.Clock.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal($"portfolio-sipho-{today}.pdf", response.Content.Headers.ContentDisposition?.FileName);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
        AssertPdf(await response.Content.ReadAsByteArrayAsync());
        Assert.Contains(_fixture.Logs.Lines, line => line.Contains($"1 projects, {keys.Count} photos", StringComparison.Ordinal));
    }

    [Fact]
    public async Task MyPortfolioPdf_NoProjects_StillMakesAPdf()
    {
        var child = await _fixture.NewChildAsync();

        var response = await child.Client.GetAsync("/me/portfolio.pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertPdf(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task MyPortfolioPdf_PhotoThatIsNotAnImage_IsLeftOutInsteadOfFailing()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var key = (await MissionKeysAsync(child.Client, assignmentId))[0];
        await _evidence.AddAsync(child.Client, assignmentId, key, bytes: EvidenceClient.Bytes(1500)); // jpeg by name only

        var response = await child.Client.GetAsync("/me/portfolio.pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertPdf(await response.Content.ReadAsByteArrayAsync());
        Assert.Contains(_fixture.Logs.Lines, line => line.Contains("0 photos", StringComparison.Ordinal));
    }

    [Fact]
    public async Task MyPortfolioPdf_VoiceNoteOnly_StillMakesAPdf()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var key = (await MissionKeysAsync(child.Client, assignmentId))[0];
        await _evidence.AddAsync(child.Client, assignmentId, key, "Audio", "audio/webm", EvidenceClient.AudioBytes("audio/webm", 1200));

        var response = await child.Client.GetAsync("/me/portfolio.pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertPdf(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task ParentPortfolioPdf_OwnChildSucceedsAndOtherFamilysChildIsNotFound()
    {
        var child = await _fixture.NewChildAsync("Sipho");
        await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);
        var stranger = await ParentOfAsync(await _fixture.NewChildAsync("Lerato"));

        var own = await parent.GetAsync($"/parent/children/{child.ChildId}/portfolio.pdf");
        var other = await stranger.GetAsync($"/parent/children/{child.ChildId}/portfolio.pdf");
        var unknown = await parent.GetAsync($"/parent/children/{Guid.NewGuid()}/portfolio.pdf");

        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal("application/pdf", own.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("portfolio-sipho-", own.Content.Headers.ContentDisposition?.FileName, StringComparison.Ordinal);
        Assert.Contains("no-store", own.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
        AssertPdf(await own.Content.ReadAsByteArrayAsync());
        foreach (var refused in new[] { other, unknown })
        {
            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            Assert.Equal("child_not_found", (await CookieClient.ReadAsync(refused)).GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task ParentPortfolioPdf_ASibling_GetsOnlyThatChildsPortfolio()
    {
        var first = await _fixture.NewChildAsync("Lwazi");
        var second = await _fixture.SiblingAsync(first, "Thandi");
        await FinishedQuestAsync(first);
        var parent = await ParentOfAsync(first);

        var response = await parent.GetAsync($"/parent/children/{second.ChildId}/portfolio.pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("portfolio-thandi-", response.Content.Headers.ContentDisposition?.FileName, StringComparison.Ordinal);
        Assert.Contains(_fixture.Logs.Lines, line => line.Contains("0 projects, 0 photos", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Logs_NeverHoldTheChildsNameOrAReadLink()
    {
        var child = await _fixture.NewChildAsync("Portfolio-Unique-Name");
        await FinishedQuestAsync(child);
        await child.Client.GetAsync("/me/portfolio");
        await child.Client.GetAsync("/me/portfolio.pdf");

        Assert.DoesNotContain(_fixture.Logs.Lines, line => line.Contains("Portfolio-Unique-Name", StringComparison.Ordinal));
        Assert.DoesNotContain(_fixture.Logs.Lines, line => line.Contains("sig=", StringComparison.Ordinal));
    }

    // ---- who may call what ----

    [Fact]
    public async Task Endpoints_WrongActor_AreRefused()
    {
        var child = await _fixture.NewChildAsync();
        var parent = await ParentOfAsync(child);

        // A child session on the browser: the adult-only route says 403.
        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.GetAsync($"/parent/children/{child.ChildId}/portfolio.pdf")).StatusCode);

        // An adult without a child session cannot read the child routes.
        Assert.True((await parent.GetAsync("/me/portfolio")).StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
        Assert.True((await parent.GetAsync("/me/portfolio.pdf")).StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);

        // Nobody signed in.
        using var anonymous = _fixture.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/me/portfolio")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/me/portfolio.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/parent/children/{child.ChildId}/portfolio.pdf")).StatusCode);
    }

    // ---- the contract ----

    [Fact]
    public async Task OpenApi_ListsThePortfolioEndpointsWithTypedResponses()
    {
        using var client = _fixture.CreateClient();

        var doc = await CookieClient.ReadAsync(await client.GetAsync("/openapi/v1.json"));

        var paths = doc.GetProperty("paths");
        var page = paths.GetProperty("/me/portfolio").GetProperty("get").GetProperty("responses").GetProperty("200").GetProperty("content");
        Assert.Contains("PortfolioView", page.GetProperty("application/json").GetProperty("schema").GetRawText(), StringComparison.Ordinal);
        foreach (var route in new[] { "/me/portfolio.pdf", "/parent/children/{childId}/portfolio.pdf" })
        {
            var content = paths.GetProperty(route).GetProperty("get").GetProperty("responses").GetProperty("200").GetProperty("content");
            Assert.True(content.TryGetProperty("application/pdf", out var pdf), route);
            Assert.Equal("string", pdf.GetProperty("schema").GetProperty("type").GetString());
        }
    }
}
