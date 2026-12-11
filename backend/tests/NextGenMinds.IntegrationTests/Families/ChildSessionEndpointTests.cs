using System.Net;
using NextGenMinds.Api.Modules.Families.ChildSessions;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class ChildSessionEndpointTests(ChildSessionApiFixture fixture) : IClassFixture<ChildSessionApiFixture>
{
    private const string _adultCookie = "ngm.adult";
    private const string _childCookie = "ngm.child";
    private const string _pin = "2486";

    private static Task<HttpResponseMessage> LogInAsync(CookieClient client, Guid childId, string pin) =>
        client.PostAsync("/auth/child-session", new { childId, pin });

    private async Task<(CookieClient Client, Guid ChildId)> ParentWithChildAsync(string name = "Sipho")
    {
        var (client, _, _) = await fixture.SignUpParentAsync();
        return (client, await ChildSessionApiFixture.AddChildAsync(client, name, _pin));
    }

    [Fact]
    public async Task CreateChildSession_CorrectPin_Returns200WithSessionAndCookie()
    {
        var (client, childId) = await ParentWithChildAsync("Sipho");

        var response = await LogInAsync(client, childId, _pin);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal(childId, body.GetProperty("childId").GetGuid());
        Assert.Equal("Sipho", body.GetProperty("displayName").GetString());
        Assert.Equal("create", body.GetProperty("avatar").GetString());
        Assert.False(body.TryGetProperty("pin", out _));
        Assert.True(client.Cookies.ContainsKey(_childCookie));
    }

    [Fact]
    public async Task CreateChildSession_CookieFlags_AreHttpOnlyLaxAndSliding()
    {
        var (client, childId) = await ParentWithChildAsync();

        var response = await LogInAsync(client, childId, _pin);

        var header = response.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith($"{_childCookie}=", StringComparison.Ordinal));
        Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", header, StringComparison.OrdinalIgnoreCase);
        // A session cookie: no fixed Expires or Max-Age, the 60 minutes live in the encrypted ticket.
        Assert.DoesNotContain("expires=", header, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("max-age=", header, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateChildSession_NoAdultCookie_Returns401()
    {
        var (client, childId) = await ParentWithChildAsync();
        client.Drop(_adultCookie);

        var response = await LogInAsync(client, childId, _pin);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_childCookie));
    }

    [Fact]
    public async Task CreateChildSession_OtherFamilysChild_Returns404ChildNotFound()
    {
        var (_, otherChildId) = await ParentWithChildAsync("Other");
        var (client, _) = await ParentWithChildAsync("Mine");

        var response = await LogInAsync(client, otherChildId, _pin);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("child_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task CreateChildSession_UnknownChild_Returns404WithSameBodyShape()
    {
        var (client, _) = await ParentWithChildAsync();

        var response = await LogInAsync(client, Guid.NewGuid(), _pin);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("child_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task CreateChildSession_WrongPins_CountDownAttemptsLeftThenLock()
    {
        var (client, childId) = await ParentWithChildAsync();

        foreach (var expectedLeft in new[] { 4, 3, 2, 1 })
        {
            var response = await LogInAsync(client, childId, "0000");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            var body = await CookieClient.ReadAsync(response);
            Assert.Equal("wrong_pin", body.GetProperty("code").GetString());
            Assert.Equal(expectedLeft, body.GetProperty("attemptsLeft").GetInt32());
        }

        var fifth = await LogInAsync(client, childId, "0000");

        Assert.Equal(HttpStatusCode.Locked, fifth.StatusCode);
        var locked = await CookieClient.ReadAsync(fifth);
        Assert.Equal("pin_locked", locked.GetProperty("code").GetString());
        Assert.True(locked.GetProperty("lockedUntil").GetDateTimeOffset() > fixture.Clock.GetUtcNow());
    }

    [Fact]
    public async Task CreateChildSession_Locked_RejectsEvenTheRightPinUntilTenMinutesPass()
    {
        var (client, childId) = await ParentWithChildAsync();
        for (var i = 0; i < 5; i++)
        {
            await LogInAsync(client, childId, "0000");
        }

        Assert.Equal(HttpStatusCode.Locked, (await LogInAsync(client, childId, _pin)).StatusCode);

        fixture.Clock.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));
        Assert.Equal(HttpStatusCode.Locked, (await LogInAsync(client, childId, _pin)).StatusCode);

        fixture.Clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, childId, _pin)).StatusCode);
    }

    [Fact]
    public async Task CreateChildSession_FiveFailuresButNoLockStored_LocksThenRecoversAfterLockDuration()
    {
        var (client, childId) = await ParentWithChildAsync();
        await fixture.SetPinStateAsync(childId, ChildSessionService.MaxFailedAttempts);

        var locked = await LogInAsync(client, childId, _pin);

        Assert.Equal(HttpStatusCode.Locked, locked.StatusCode);
        Assert.True((await CookieClient.ReadAsync(locked)).GetProperty("lockedUntil").GetDateTimeOffset() > fixture.Clock.GetUtcNow());

        fixture.Clock.Advance(ChildSessionService.LockDuration + TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, childId, _pin)).StatusCode);
    }

    [Fact]
    public async Task CreateChildSession_AfterLockExpires_CountStartsAgainAtFiveTries()
    {
        var (client, childId) = await ParentWithChildAsync();
        for (var i = 0; i < 5; i++)
        {
            await LogInAsync(client, childId, "0000");
        }

        fixture.Clock.Advance(TimeSpan.FromMinutes(11));
        var response = await LogInAsync(client, childId, "0000");

        Assert.Equal(4, (await CookieClient.ReadAsync(response)).GetProperty("attemptsLeft").GetInt32());
    }

    [Fact]
    public async Task CreateChildSession_CorrectPin_ResetsTheFailedCount()
    {
        var (client, childId) = await ParentWithChildAsync();
        for (var i = 0; i < 3; i++)
        {
            await LogInAsync(client, childId, "0000");
        }

        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, childId, _pin)).StatusCode);

        var next = await LogInAsync(client, childId, "0000");
        Assert.Equal(4, (await CookieClient.ReadAsync(next)).GetProperty("attemptsLeft").GetInt32());
    }

    [Fact]
    public async Task CreateChildSession_OneChildLocked_SiblingCanStillLogIn()
    {
        var (client, locked) = await ParentWithChildAsync("Locked");
        var sibling = await ChildSessionApiFixture.AddChildAsync(client, "Sibling", "1357");
        for (var i = 0; i < 5; i++)
        {
            await LogInAsync(client, locked, "0000");
        }

        Assert.Equal(HttpStatusCode.Locked, (await LogInAsync(client, locked, _pin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, sibling, "1357")).StatusCode);
    }

    [Fact]
    public async Task CreateChildSession_MalformedPin_CountsAsWrong()
    {
        var (client, childId) = await ParentWithChildAsync();

        var response = await client.PostAsync("/auth/child-session", new { childId, pin = (string?)null });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("wrong_pin", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetChildSession_WithAdultAndChildCookies_Returns200AndTenantFilterFindsTheChild()
    {
        var (client, childId) = await ParentWithChildAsync("Zuri");
        await LogInAsync(client, childId, _pin);

        var response = await client.GetAsync("/auth/child-session");

        // The name comes from a tenant-filtered query, so FamilyId resolved correctly on a Child-policy endpoint.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal(childId, body.GetProperty("childId").GetGuid());
        Assert.Equal("Zuri", body.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task GetChildSession_ChildCookieWithoutAdultCookie_Returns401()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);
        client.Drop(_adultCookie);

        var response = await client.GetAsync("/auth/child-session");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetChildSession_AfterSixtyOneIdleMinutes_Returns401()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);

        fixture.Clock.Advance(TimeSpan.FromMinutes(61));
        var response = await client.GetAsync("/auth/child-session");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetChildSession_ActivityWithinTheHour_SlidesTheExpiry()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);

        fixture.Clock.Advance(TimeSpan.FromMinutes(40));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/child-session")).StatusCode);
        fixture.Clock.Advance(TimeSpan.FromMinutes(40));
        var response = await client.GetAsync("/auth/child-session");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateChildSession_ParallelWrongPins_AtMostFiveAreCheckedThenTheRestAreLocked()
    {
        var (client, childId) = await ParentWithChildAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => LogInAsync(client, childId, "0000")));

        Assert.True(responses.Count(r => r.StatusCode == HttpStatusCode.Unauthorized) <= 4);
        Assert.Equal(20, responses.Count(r => r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Locked));
        Assert.Equal(HttpStatusCode.Locked, (await LogInAsync(client, childId, _pin)).StatusCode);
    }

    [Fact]
    public async Task CreateChildSession_WhileLocked_WrongPinDoesNotExtendTheLock()
    {
        var (client, childId) = await ParentWithChildAsync();
        for (var i = 0; i < 5; i++)
        {
            await LogInAsync(client, childId, "0000");
        }

        fixture.Clock.Advance(TimeSpan.FromMinutes(6));
        Assert.Equal(HttpStatusCode.Locked, (await LogInAsync(client, childId, "0000")).StatusCode);
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, childId, _pin)).StatusCode);
    }

    [Fact]
    public async Task GetChildSession_AdultCookieWithoutChildCookie_Returns401()
    {
        var (client, _) = await ParentWithChildAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/child-session")).StatusCode);
    }

    [Fact]
    public async Task GetChildSession_ChildCookieOfAnotherFamily_Returns401()
    {
        var (familyA, childA) = await ParentWithChildAsync("A");
        await LogInAsync(familyA, childA, _pin);
        var (familyB, _) = await ParentWithChildAsync("B");
        var mixed = fixture.CreateClient();
        mixed.Set(_adultCookie, familyB.Cookies[_adultCookie]);
        mixed.Set(_childCookie, familyA.Cookies[_childCookie]);

        var response = await mixed.GetAsync("/auth/child-session");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/children")]
    [InlineData("/auth/me")]
    public async Task AdultEndpoints_WhileChildSessionActive_Return403ChildSessionActive(string path)
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(
            ChildSessionErrorCodes.ChildSessionActive,
            (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task AddChild_WhileChildSessionActive_Returns403()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);

        var response = await client.PostAsync(
            "/children",
            new { displayName = "Sneaky", avatar = "build", ageBand = "9-10", pin = "2486" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdultEndpoints_ChildCookieOnly_Return401NotTheChildSessionCode()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);
        client.Drop(_adultCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/children")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task CreateChildSession_AnotherChildWhileOneIsActive_SwitchesChild()
    {
        var (client, first) = await ParentWithChildAsync("First");
        var second = await ChildSessionApiFixture.AddChildAsync(client, "Second", "1357");
        await LogInAsync(client, first, _pin);

        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, second, "1357")).StatusCode);

        var current = await CookieClient.ReadAsync(await client.GetAsync("/auth/child-session"));
        Assert.Equal(second, current.GetProperty("childId").GetGuid());
    }

    [Fact]
    public async Task SignIn_WhileChildSessionActive_ClearsChildCookieAndRestoresAdultEndpoints()
    {
        var (client, email, password) = await fixture.SignUpParentAsync();
        var childId = await ChildSessionApiFixture.AddChildAsync(client);
        await LogInAsync(client, childId, _pin);

        var response = await client.PostAsync("/auth/signin", new { email, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_childCookie));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/child-session")).StatusCode);
    }

    [Fact]
    public async Task SignOut_WhileChildSessionActive_ClearsChildCookie()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);

        // The adult endpoints are blocked while a child is active, but sign-out has no policy and must still work.
        var response = await client.PostAsync("/auth/signout");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_childCookie));
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), h => h.StartsWith($"{_childCookie}=;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DeleteChildSession_EndsTheSessionButKeepsTheAdult()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _pin);

        var response = await client.DeleteAsync("/auth/child-session");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_childCookie));
        // Kid mode (turned on by the child login) keeps the adult area locked.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/child-session/choices")).StatusCode);
    }

    [Fact]
    public async Task DeleteChildSession_NothingActive_Returns204()
    {
        using var client = fixture.CreateClient();

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/auth/child-session")).StatusCode);
    }

    [Fact]
    public async Task Logs_AfterChildLoginsAndFailures_ContainNoPinsOrNames()
    {
        var (client, childId) = await ParentWithChildAsync("Zanele-Unique-Name");
        await LogInAsync(client, childId, "9753");
        for (var i = 0; i < 5; i++)
        {
            await LogInAsync(client, childId, "9753");
        }

        fixture.Clock.Advance(TimeSpan.FromMinutes(11));
        await LogInAsync(client, childId, _pin);

        Assert.NotEmpty(fixture.Logs.Lines);
        Assert.DoesNotContain(fixture.Logs.Lines, line => line.Contains("Zanele-Unique-Name", StringComparison.Ordinal));
        Assert.DoesNotContain(fixture.Logs.Lines, line => line.Contains("9753", StringComparison.Ordinal));
        // Standalone token only: a 4-digit PIN can appear by chance inside GUIDs and timings.
        var standalonePin = new System.Text.RegularExpressions.Regex($@"(?<![0-9A-Za-z\-.:]){_pin}(?![0-9A-Za-z\-.:])");
        Assert.DoesNotContain(fixture.Logs.Lines, line => standalonePin.IsMatch(line));
    }

    [Fact]
    public async Task OpenApi_DescribesChildSessionEndpointsAndSchema()
    {
        using var client = fixture.CreateClient();

        var doc = await CookieClient.ReadAsync(await client.GetAsync("/openapi/v1.json"));

        var path = doc.GetProperty("paths").GetProperty("/auth/child-session");
        Assert.True(path.TryGetProperty("get", out _));
        Assert.True(path.TryGetProperty("post", out _));
        Assert.True(path.TryGetProperty("delete", out _));
        Assert.True(doc.GetProperty("components").GetProperty("schemas").TryGetProperty("ChildSession", out _));
    }
}
