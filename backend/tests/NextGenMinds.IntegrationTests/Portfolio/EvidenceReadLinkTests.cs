using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Portfolio;

/// <summary>Read links stay the same URL within one window and tell the browser it may keep the file privately.</summary>
public sealed class EvidenceReadLinkTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<(QuestRequestApiFixture.ChildLogin Child, string ListPath)> AddOneAsync()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var response = await child.Client.GetAsync($"/assignments/{assignmentId}");
        var key = (await CookieClient.ReadAsync(response)).GetProperty("missions")[0].GetProperty("key").GetString()!;
        await _evidence.AddAsync(child.Client, assignmentId, key);
        return (child, $"/assignments/{assignmentId}/missions/{key}/evidence");
    }

    private static async Task<string> ReadUrlAsync(QuestRequestApiFixture.ChildLogin child, string listPath) =>
        (await CookieClient.ReadAsync(await child.Client.GetAsync(listPath))).GetProperty("items")[0].GetProperty("url").GetString()!;

    [Fact]
    public async Task ListEvidence_TwiceInOneWindow_ReturnsTheSameReadLink()
    {
        var (child, listPath) = await AddOneAsync();

        var first = await ReadUrlAsync(child, listPath);
        var second = await ReadUrlAsync(child, listPath);

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task ReadLink_Fetched_LetsOnlyThisBrowserKeepTheFile()
    {
        var (child, listPath) = await AddOneAsync();
        var readUrl = await ReadUrlAsync(child, listPath);
        using var http = new HttpClient();

        var response = await http.GetAsync(readUrl);

        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.Private, "read link must not be cacheable by shared caches");
        Assert.Equal(TimeSpan.FromMinutes(5), response.Headers.CacheControl?.MaxAge);
    }
}
