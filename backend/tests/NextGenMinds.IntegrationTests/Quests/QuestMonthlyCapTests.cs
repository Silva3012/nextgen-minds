using System.Globalization;
using System.Net;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>D-024: the month's AI cost cap. Own database, because the cap is shared by every child.</summary>
public sealed class QuestMonthlyCapTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public async Task DisposeAsync() => await _fixture.ExecuteAsync("""DELETE FROM insights."AiCallLogs" """);

    private async Task SeedCostAsync(decimal costUsd, DateTimeOffset at) =>
        await _fixture.ExecuteAsync(
            $"""
            INSERT INTO insights."AiCallLogs" ("Id","Purpose","PromptVersion","Model","InputTokens","OutputTokens","CostUsd","LatencyMs","Outcome","RejectionCodes","CreatedAt")
            VALUES (gen_random_uuid(),'quest-generation','v1','m',1,1,{costUsd.ToString(CultureInfo.InvariantCulture)},1,'succeeded',ARRAY[]::text[],'{at:O}');
            """);

    private static async Task<HttpResponseMessage> RequestAsync(CookieClient client) =>
        await client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());

    [Fact]
    public async Task Post_MonthsCostAtTheCap_Returns429MonthlyCapReachedAndQueuesNothing()
    {
        var child = await _fixture.NewChildAsync();
        await SeedCostAsync(5m, _fixture.Clock.GetUtcNow());

        var response = await RequestAsync(child.Client);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("monthly_cap_reached", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'"""));
        Assert.Empty(_fixture.Generator.Seen);
    }

    [Fact]
    public async Task Post_CostsAddUpAcrossCallsToReachTheCap()
    {
        var child = await _fixture.NewChildAsync();
        await SeedCostAsync(3m, _fixture.Clock.GetUtcNow());
        await SeedCostAsync(2m, _fixture.Clock.GetUtcNow());

        Assert.Equal(HttpStatusCode.TooManyRequests, (await RequestAsync(child.Client)).StatusCode);
    }

    [Fact]
    public async Task Post_MonthsCostJustUnderTheCap_IsAccepted()
    {
        var child = await _fixture.NewChildAsync();
        await SeedCostAsync(4.99m, _fixture.Clock.GetUtcNow());

        Assert.Equal(HttpStatusCode.Accepted, (await RequestAsync(child.Client)).StatusCode);
    }

    [Fact]
    public async Task Post_CostFromLastMonth_DoesNotCount()
    {
        var child = await _fixture.NewChildAsync();
        await SeedCostAsync(100m, QuestLimitWindows.MonthStart(_fixture.Clock.GetUtcNow()).AddSeconds(-1));

        Assert.Equal(HttpStatusCode.Accepted, (await RequestAsync(child.Client)).StatusCode);
    }

    [Fact]
    public async Task Post_CapReachedThenNextMonthStarts_IsAcceptedAgain()
    {
        var child = await _fixture.NewChildAsync();
        await SeedCostAsync(6m, _fixture.Clock.GetUtcNow());
        Assert.Equal(HttpStatusCode.TooManyRequests, (await RequestAsync(child.Client)).StatusCode);

        var untilNextMonth = QuestLimitWindows.NextMonthStart(_fixture.Clock.GetUtcNow()) - _fixture.Clock.GetUtcNow();
        _fixture.Clock.Advance(untilNextMonth);
        var nextMonth = await _fixture.LogInAgainAsync(child); // the cookies do not last that long

        Assert.Equal(HttpStatusCode.Accepted, (await RequestAsync(nextMonth)).StatusCode);
    }
}
