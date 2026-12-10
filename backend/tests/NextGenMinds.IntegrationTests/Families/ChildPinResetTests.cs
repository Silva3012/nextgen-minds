using System.Net;
using System.Text.RegularExpressions;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class ChildPinResetTests(ChildSessionApiFixture fixture) : IClassFixture<ChildSessionApiFixture>
{
    private const string _oldPin = "2486";
    private const string _newPin = "9137";

    private static Task<HttpResponseMessage> LogInAsync(CookieClient client, Guid childId, string pin) =>
        client.PostAsync("/auth/child-session", new { childId, pin });

    private static Task<HttpResponseMessage> ResetAsync(CookieClient client, Guid childId, object pin) =>
        client.PutAsync($"/children/{childId}/pin", new { pin });

    private async Task<(CookieClient Client, Guid ChildId)> ParentWithChildAsync(string name = "Sipho")
    {
        var (client, _, _) = await fixture.SignUpParentAsync();
        return (client, await ChildSessionApiFixture.AddChildAsync(client, name, _oldPin));
    }

    [Fact]
    public async Task SetPin_ValidPin_Returns204AndSwitchesWhichPinWorks()
    {
        var (client, childId) = await ParentWithChildAsync();

        var response = await ResetAsync(client, childId, _newPin);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        var old = await LogInAsync(client, childId, _oldPin);
        Assert.Equal(HttpStatusCode.Unauthorized, old.StatusCode);
        Assert.Equal("wrong_pin", (await CookieClient.ReadAsync(old)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, childId, _newPin)).StatusCode);
    }

    [Fact]
    public async Task SetPin_LockedChild_ClearsLockSoNewPinLogsInAtOnce()
    {
        var (client, childId) = await ParentWithChildAsync();
        for (var i = 0; i < 5; i++)
        {
            await LogInAsync(client, childId, "0000");
        }

        Assert.Equal(HttpStatusCode.Locked, (await LogInAsync(client, childId, _oldPin)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, childId, _newPin)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, childId, _newPin)).StatusCode);
    }

    [Fact]
    public async Task SetPin_AfterWrongGuesses_ResetsTheFailedCount()
    {
        var (client, childId) = await ParentWithChildAsync();
        for (var i = 0; i < 3; i++)
        {
            await LogInAsync(client, childId, "0000");
        }

        await ResetAsync(client, childId, _newPin);

        var next = await LogInAsync(client, childId, "0000");
        Assert.Equal(4, (await CookieClient.ReadAsync(next)).GetProperty("attemptsLeft").GetInt32());
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("1111")]
    public async Task SetPin_EasyPin_Returns400WithFieldCode(string pin)
    {
        var (client, childId) = await ParentWithChildAsync();

        var response = await ResetAsync(client, childId, pin);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.True(body.GetProperty("errors").TryGetProperty("pin", out _));
        Assert.Equal("pin_too_easy", body.GetProperty("fieldCodes").GetProperty("pin").GetString());
        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(client, childId, _oldPin)).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12")]
    [InlineData("24861")]
    [InlineData("abcd")]
    public async Task SetPin_MalformedPin_Returns400WithoutFieldCode(string pin)
    {
        var (client, childId) = await ParentWithChildAsync();

        var response = await ResetAsync(client, childId, pin);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.True(body.GetProperty("errors").TryGetProperty("pin", out _));
        Assert.False(body.TryGetProperty("fieldCodes", out _));
    }

    [Fact]
    public async Task SetPin_MissingPin_Returns400()
    {
        var (client, childId) = await ParentWithChildAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync($"/children/{childId}/pin", new { })).StatusCode);
    }

    [Fact]
    public async Task SetPin_OtherFamilysChild_Returns404AndLeavesTheirPinAlone()
    {
        var (otherClient, otherChildId) = await ParentWithChildAsync("Other");
        var (client, _) = await ParentWithChildAsync("Mine");

        var response = await ResetAsync(client, otherChildId, _newPin);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("child_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.OK, (await LogInAsync(otherClient, otherChildId, _oldPin)).StatusCode);
    }

    [Fact]
    public async Task SetPin_UnknownChild_Returns404ChildNotFound()
    {
        var (client, _) = await ParentWithChildAsync();

        var response = await ResetAsync(client, Guid.NewGuid(), _newPin);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("child_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task SetPin_NoAdultCookie_Returns401()
    {
        var (client, childId) = await ParentWithChildAsync();
        client.Drop("ngm.adult");

        Assert.Equal(HttpStatusCode.Unauthorized, (await ResetAsync(client, childId, _newPin)).StatusCode);
    }

    [Fact]
    public async Task SetPin_WhileChildSessionActive_Returns403ChildSessionActive()
    {
        var (client, childId) = await ParentWithChildAsync();
        await LogInAsync(client, childId, _oldPin);

        var response = await ResetAsync(client, childId, _newPin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("child_session_active", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task SetPin_Success_ResponseAndLogsNeverContainThePin()
    {
        var (client, childId) = await ParentWithChildAsync("Pin-Reset-Unique-Name");

        var response = await ResetAsync(client, childId, _newPin);
        await ResetAsync(client, childId, "1234");

        Assert.DoesNotContain(_newPin, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.NotEmpty(fixture.Logs.Lines);
        Assert.DoesNotContain(fixture.Logs.Lines, line => line.Contains("Pin-Reset-Unique-Name", StringComparison.Ordinal));
        var standalone = new Regex($@"(?<![0-9A-Za-z\-.:])({_newPin}|1234)(?![0-9A-Za-z\-.:])");
        Assert.DoesNotContain(fixture.Logs.Lines, line => standalone.IsMatch(line));
    }

    [Fact]
    public async Task OpenApi_ListsPutChildPin()
    {
        using var client = fixture.CreateClient();

        var doc = await CookieClient.ReadAsync(await client.GetAsync("/openapi/v1.json"));

        Assert.True(doc.GetProperty("paths").GetProperty("/children/{id}/pin").TryGetProperty("put", out _));
    }
}
