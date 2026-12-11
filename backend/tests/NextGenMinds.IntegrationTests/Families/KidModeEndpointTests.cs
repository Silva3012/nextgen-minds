using System.Net;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class KidModeEndpointTests(ChildSessionApiFixture fixture) : IClassFixture<ChildSessionApiFixture>
{
    private const string _adultCookie = "ngm.adult";
    private const string _childCookie = "ngm.child";
    private const string _kidModeCookie = "ngm.kidmode";
    private const string _pin = "2486";

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await CookieClient.ReadAsync(response)).GetProperty("code").GetString();

    private async Task<(CookieClient Client, string Email, string Password, Guid ChildId)> ParentWithChildAsync(string name = "Sipho")
    {
        var (client, email, password) = await fixture.SignUpParentAsync();
        return (client, email, password, await ChildSessionApiFixture.AddChildAsync(client, name, _pin));
    }

    [Fact]
    public async Task TurnOnKidMode_SignedInAdult_Returns204AndPersistentCookie()
    {
        var (client, _, _, _) = await ParentWithChildAsync();

        var response = await client.PostAsync("/auth/kid-mode");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var header = response.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith($"{_kidModeCookie}=", StringComparison.Ordinal));
        Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=", header, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TurnOnKidMode_NoAdult_Returns401AndNoCookie()
    {
        using var client = fixture.CreateClient();

        var response = await client.PostAsync("/auth/kid-mode");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_kidModeCookie));
    }

    [Theory]
    [InlineData("/children")]
    [InlineData("/auth/me")]
    public async Task AdultEndpoints_KidModeOn_Return403KidModeOn(string path)
    {
        var (client, _, _, _) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("kid_mode_on", await CodeAsync(response));
    }

    [Fact]
    public async Task AddChild_KidModeOn_Returns403()
    {
        var (client, _, _, _) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");

        var response = await client.PostAsync(
            "/children",
            new { displayName = "Sneaky", avatar = "build", ageBand = "9-10", pin = "2486" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ResetPin_KidModeOn_Returns403KidModeOn()
    {
        var (client, _, _, childId) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");

        var response = await client.PutAsync($"/children/{childId}/pin", new { pin = "7391" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("kid_mode_on", await CodeAsync(response));
    }

    [Fact]
    public async Task AdultEndpoints_KidModeOnWithoutAdultCookie_Return401()
    {
        var (client, _, _, _) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");
        client.Drop(_adultCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/children")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task AdultEndpoints_ChildLoggedInDuringKidMode_ReturnChildSessionActive()
    {
        var (client, _, _, childId) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");
        await client.PostAsync("/auth/child-session", new { childId, pin = _pin });

        var response = await client.GetAsync("/children");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("child_session_active", await CodeAsync(response));
    }

    [Fact]
    public async Task ChildLogin_WithoutPriorKidMode_TurnsKidModeOn()
    {
        var (client, _, _, childId) = await ParentWithChildAsync();

        await client.PostAsync("/auth/child-session", new { childId, pin = _pin });

        Assert.True(client.Cookies.ContainsKey(_kidModeCookie));
    }

    [Fact]
    public async Task ChildLogout_KeepsKidModeOn()
    {
        var (client, _, _, childId) = await ParentWithChildAsync();
        await client.PostAsync("/auth/child-session", new { childId, pin = _pin });

        var logout = await client.DeleteAsync("/auth/child-session");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_childCookie));
        Assert.True(client.Cookies.ContainsKey(_kidModeCookie));
        var response = await client.GetAsync("/children");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("kid_mode_on", await CodeAsync(response));
    }

    [Fact]
    public async Task SignIn_KidModeOn_ClearsKidModeAndRestoresAdultEndpoints()
    {
        var (client, email, password, _) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");

        var response = await client.PostAsync("/auth/signin", new { email, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_kidModeCookie));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/children")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task SignIn_WrongPassword_KeepsKidModeOn()
    {
        var (client, email, _, _) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");

        var response = await client.PostAsync("/auth/signin", new { email, password = "not the password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(client.Cookies.ContainsKey(_kidModeCookie));
    }

    [Fact]
    public async Task SignOut_KidModeOn_ClearsKidModeCookie()
    {
        var (client, _, _, _) = await ParentWithChildAsync();
        await client.PostAsync("/auth/kid-mode");

        var response = await client.PostAsync("/auth/signout");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(client.Cookies.ContainsKey(_kidModeCookie));
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), h => h.StartsWith($"{_kidModeCookie}=;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Choices_KidModeOn_ListsOnlyOwnFamilysChildrenWithoutExtras()
    {
        var (client, _, _, first) = await ParentWithChildAsync("First");
        var second = await ChildSessionApiFixture.AddChildAsync(client, "Second", "1357");
        await ParentWithChildAsync("Other");
        var expected = (await CookieClient.ReadAsync(await client.GetAsync("/children")))
            .EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ToList();
        await client.PostAsync("/auth/kid-mode");

        var response = await client.GetAsync("/auth/child-session/choices");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = (await CookieClient.ReadAsync(response)).EnumerateArray().ToList();
        Assert.Equal(expected, items.Select(i => i.GetProperty("childId").GetGuid()));
        Assert.Equal(new[] { first, second }.Order(), expected.Order());
        Assert.All(items, i => Assert.Equal(["childId", "displayName", "avatar"], i.EnumerateObject().Select(p => p.Name)));
    }

    [Fact]
    public async Task Choices_NoAdult_Returns401()
    {
        using var client = fixture.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/child-session/choices")).StatusCode);
    }

    [Fact]
    public async Task KidModeCookieFromAnotherFamily_IsIgnoredAndNeverGrantsAccess()
    {
        var (familyA, _, _, _) = await ParentWithChildAsync("A");
        var (familyB, _, _, _) = await ParentWithChildAsync("B");
        await familyB.PostAsync("/auth/kid-mode");
        familyA.Set(_kidModeCookie, familyB.Cookies[_kidModeCookie]);

        // A is unaffected by B's marker...
        Assert.Equal(HttpStatusCode.OK, (await familyA.GetAsync("/children")).StatusCode);

        // ...and B's marker without any adult cookie opens nothing.
        using var stranger = fixture.CreateClient();
        stranger.Set(_kidModeCookie, familyB.Cookies[_kidModeCookie]);
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/children")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/auth/child-session/choices")).StatusCode);
    }

    [Fact]
    public async Task OpenApi_ListsKidModeEndpointsAndChildChoice()
    {
        using var client = fixture.CreateClient();

        var document = await CookieClient.ReadAsync(await client.GetAsync("/openapi/v1.json"));

        var paths = document.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/auth/kid-mode", out var kidMode) && kidMode.TryGetProperty("post", out _));
        Assert.True(paths.TryGetProperty("/auth/child-session/choices", out var choices) && choices.TryGetProperty("get", out _));
        Assert.True(document.GetProperty("components").GetProperty("schemas").TryGetProperty("ChildChoice", out _));
    }
}
