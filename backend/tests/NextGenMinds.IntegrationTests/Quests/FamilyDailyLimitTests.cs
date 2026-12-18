using System.Net;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>D-030: ten Quest requests per family per UTC day on top of five per child. Same 429 shape as the child's limit, its own code.</summary>
public sealed class FamilyDailyLimitTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task AskAsync(CookieClient client, int times)
    {
        for (var i = 0; i < times; i++)
        {
            Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
        }
    }

    private async Task<long> RequestsOfAsync(Guid childId) =>
        await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{childId}'""");

    [Fact]
    public async Task Post_ThirdSiblingAfterTheFamilyMadeTen_Returns429FamilyDailyLimitReachedAndQueuesNothing()
    {
        var first = await _fixture.NewChildAsync("Ayanda");
        var second = await _fixture.SiblingAsync(first, "Bongi");
        var third = await _fixture.SiblingAsync(first, "Cebo");
        await AskAsync(first.Client, 5);
        await AskAsync(second.Client, 5);

        var response = await third.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal("family_daily_limit_reached", body.GetProperty("code").GetString());
        Assert.Equal(429, body.GetProperty("status").GetInt32());
        Assert.Equal(0L, await RequestsOfAsync(third.ChildId));
    }

    [Fact]
    public async Task Post_AChildAtTheirOwnLimit_StillGetsTheChildCode()
    {
        var first = await _fixture.NewChildAsync();
        var second = await _fixture.SiblingAsync(first, "Bongi");
        await AskAsync(first.Client, 5);
        await AskAsync(second.Client, 5); // the family is now at ten too

        var response = await first.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("daily_limit_reached", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Post_AtNineForTheFamily_TheTenthIsAllowedAndTheEleventhIsNot()
    {
        var first = await _fixture.NewChildAsync();
        var second = await _fixture.SiblingAsync(first, "Bongi");
        var third = await _fixture.SiblingAsync(first, "Cebo");
        await AskAsync(first.Client, 5);
        await AskAsync(second.Client, 4);

        Assert.Equal(HttpStatusCode.Accepted, (await third.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
        var eleventh = await third.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());

        Assert.Equal(HttpStatusCode.TooManyRequests, eleventh.StatusCode);
        Assert.Equal("family_daily_limit_reached", (await CookieClient.ReadAsync(eleventh)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Post_AnotherFamilysRequests_DoNotCountAgainstThisFamily()
    {
        var busy = await _fixture.NewChildAsync("Ayanda");
        var busySibling = await _fixture.SiblingAsync(busy, "Bongi");
        await AskAsync(busy.Client, 5);
        await AskAsync(busySibling.Client, 5);
        var quiet = await _fixture.NewChildAsync("Dudu");

        Assert.Equal(HttpStatusCode.Accepted, (await quiet.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
    }

    [Fact]
    public async Task Post_TheNextUtcDay_ResetsTheFamilyLimit()
    {
        var first = await _fixture.NewChildAsync();
        var second = await _fixture.SiblingAsync(first, "Bongi");
        var third = await _fixture.SiblingAsync(first, "Cebo");
        await AskAsync(first.Client, 5);
        await AskAsync(second.Client, 5);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await third.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);

        _fixture.Clock.Advance(TimeSpan.FromHours(24));
        var tomorrow = await _fixture.LogInAgainAsync(third);

        Assert.Equal(HttpStatusCode.Accepted, (await tomorrow.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
    }

    [Fact]
    public async Task Regenerate_WhenTheFamilyIsAtTheLimit_Returns429FamilyDailyLimitReached()
    {
        var first = await _fixture.NewChildAsync();
        var second = await _fixture.SiblingAsync(first, "Bongi");
        var third = await _fixture.SiblingAsync(first, "Cebo");
        var created = await third.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(third.Client, (await CookieClient.ReadAsync(created)).GetProperty("id").GetGuid());
        var questId = done.GetProperty("questId").GetGuid();
        await AskAsync(first.Client, 5);
        await AskAsync(second.Client, 4); // with Cebo's one, ten

        var response = await third.Client.PostAsync($"/quests/{questId}/regenerate");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("family_daily_limit_reached", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }
}
