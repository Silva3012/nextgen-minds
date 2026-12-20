using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Portfolio.Pdf;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.RateLimiting;

/// <summary>D-030: each limited route answers 429 too_many_requests with Retry-After once its allowance for the client address is used.</summary>
public sealed class RateLimitTests(RateLimitApiFixture fixture) : IClassFixture<RateLimitApiFixture>
{
    private static int _next = 10;

    private readonly RateLimitApiFixture _fixture = fixture;

    /// <summary>A client address no other test uses, set on every client the fixture makes from now on.</summary>
    private string NewAddress()
    {
        var address = $"198.51.{Interlocked.Increment(ref _next) / 250}.{Interlocked.Increment(ref _next) % 250}";
        _fixture.ClientAddress = address;
        return address;
    }

    private static async Task AssertTooManyAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal("too_many_requests", body.GetProperty("code").GetString());
        Assert.Equal(429, body.GetProperty("status").GetInt32());
        Assert.Equal("Slow down a little and try again in a minute.", body.GetProperty("title").GetString());
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString(), StringComparison.Ordinal);
        Assert.True(response.Headers.TryGetValues("Retry-After", out var values), "Retry-After is missing");
        var seconds = int.Parse(values!.Single(), System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(seconds, 1, 60);
    }

    private static Task<HttpResponseMessage> BadSignInAsync(CookieClient client) =>
        client.PostAsync("/auth/signin", new { email = $"nobody-{Guid.NewGuid():N}@example.com", password = "not the password" });

    [Fact]
    public async Task SignIn_FourthAttemptInAMinute_Returns429TooManyRequestsWithRetryAfter()
    {
        NewAddress();
        var client = _fixture.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await BadSignInAsync(client)).StatusCode);
        }

        await AssertTooManyAsync(await BadSignInAsync(client));
    }

    [Fact]
    public async Task SignUp_SharesTheSignInAllowance()
    {
        NewAddress();
        var client = _fixture.CreateClient();
        await BadSignInAsync(client);
        await BadSignInAsync(client);
        var email = $"parent-{Guid.NewGuid():N}@example.com";
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsync("/auth/signup", new { name = "P", email, password = "correct horse battery", consent = true })).StatusCode);

        await AssertTooManyAsync(await client.PostAsync("/auth/signup", new { name = "P", email = $"two-{email}", password = "correct horse battery", consent = true }));
    }

    [Fact]
    public async Task SignIn_AnotherAddress_HasItsOwnAllowance()
    {
        NewAddress();
        var busy = _fixture.CreateClient();
        for (var i = 0; i < 4; i++)
        {
            await BadSignInAsync(busy);
        }

        NewAddress();
        var other = _fixture.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await BadSignInAsync(other)).StatusCode);
    }

    [Fact]
    public async Task PinLogin_FourthAttemptInAMinute_Returns429NotTheChildPinLockout()
    {
        NewAddress();
        var child = await _fixture.NewChildAsync(); // sign-up, then one PIN login
        var wrong = new { childId = child.ChildId, pin = "1111" };

        Assert.Equal(HttpStatusCode.Unauthorized, (await child.Client.PostAsync("/auth/child-session", wrong)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await child.Client.PostAsync("/auth/child-session", wrong)).StatusCode);

        // 429 too_many_requests (checked inside), not the child's own PIN lockout (423 pin_locked).
        await AssertTooManyAsync(await child.Client.PostAsync("/auth/child-session", wrong));
    }

    [Fact]
    public async Task QuestRequests_NewAndRegenerate_ShareOneAllowanceOfThreeAMinute()
    {
        NewAddress();
        var child = await _fixture.NewChildAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await child.Client.PostAsync($"/quests/{Guid.NewGuid()}/regenerate")).StatusCode);

        await AssertTooManyAsync(await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody()));
        await AssertTooManyAsync(await child.Client.PostAsync($"/quests/{Guid.NewGuid()}/regenerate"));
        Assert.Equal(2L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'"""));
    }

    [Fact]
    public async Task FamilyExports_ThirdInTheWindow_Returns429TooManyRequests()
    {
        NewAddress();
        var (parent, _, _) = await _fixture.SignUpParentAsync();

        for (var i = 0; i < 2; i++)
        {
            var ok = await parent.GetAsync("/families/me/export");
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            Assert.Equal("application/zip", ok.Content.Headers.ContentType?.MediaType);
        }

        await AssertTooManyAsync(await parent.GetAsync("/families/me/export"));
    }

    [Fact]
    public async Task DeleteFamily_SharesTheSignInAllowance_AndALimitedTryDeletesNothing()
    {
        NewAddress();
        var (parent, _, password) = await _fixture.SignUpParentAsync(); // the sign-up took one of the three
        var wrong = new { password = "not the password", confirmation = "DELETE" };
        Assert.Equal(HttpStatusCode.BadRequest, (await parent.PostAsync("/families/me/delete", wrong)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await parent.PostAsync("/families/me/delete", wrong)).StatusCode);

        await AssertTooManyAsync(await parent.PostAsync("/families/me/delete", new { password, confirmation = "DELETE" }));

        Assert.Equal(HttpStatusCode.OK, (await parent.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task PdfDownloads_ThirdInAMinute_Returns429TooManyRequests()
    {
        NewAddress();
        var child = await _fixture.NewChildAsync();

        for (var i = 0; i < 2; i++)
        {
            var ok = await child.Client.GetAsync("/me/portfolio.pdf");
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            Assert.Equal("application/pdf", ok.Content.Headers.ContentType?.MediaType);
        }

        await AssertTooManyAsync(await child.Client.GetAsync("/me/portfolio.pdf"));
    }

    [Fact]
    public async Task PdfDownloads_TheParentsPdfSharesTheAddressAllowance()
    {
        NewAddress();
        var child = await _fixture.NewChildAsync();
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await parent.GetAsync($"/parent/children/{child.ChildId}/portfolio.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await child.Client.GetAsync("/me/portfolio.pdf")).StatusCode);

        await AssertTooManyAsync(await parent.GetAsync($"/parent/children/{child.ChildId}/portfolio.pdf"));
    }

    [Fact]
    public async Task PdfDownloads_EveryRenderSlotTaken_Returns429WithRetryAfterAndWorksAgainWhenOneIsFree()
    {
        NewAddress();
        var child = await _fixture.NewChildAsync();
        var gate = _fixture.Services.GetRequiredService<PdfRenderGate>();
        var held = await gate.AcquireAsync(CancellationToken.None); // the one slot, with no queue

        var refused = await child.Client.GetAsync("/me/portfolio.pdf");

        await AssertTooManyAsync(refused);
        Assert.Equal("5", refused.Headers.GetValues("Retry-After").Single());
        held.Dispose();
        Assert.Equal(HttpStatusCode.OK, (await child.Client.GetAsync("/me/portfolio.pdf")).StatusCode);
    }

    [Fact]
    public async Task PdfDownloads_NotSignedIn_IsRefusedWithoutTakingARenderSlot()
    {
        NewAddress();
        var gate = _fixture.Services.GetRequiredService<PdfRenderGate>();
        var held = await gate.AcquireAsync(CancellationToken.None);
        var anonymous = _fixture.CreateClient();

        var response = await anonymous.GetAsync("/me/portfolio.pdf");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); // authorisation answers before the render gate
        held.Dispose();
    }

    [Fact]
    public async Task ForwardedFor_OnlyTheEntryOurProxyAdded_CountsSoAClientCannotPickItsOwnAddress()
    {
        var address = NewAddress();
        var client = _fixture.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            client.Headers["X-Forwarded-For"] = $"203.0.113.{i + 1}, {address}, 10.0.0.{i + 1}"; // the left entry is the client's own claim
            Assert.Equal(HttpStatusCode.Unauthorized, (await BadSignInAsync(client)).StatusCode);
        }

        client.Headers["X-Forwarded-For"] = $"203.0.113.77, {address}, 10.0.0.9";
        await AssertTooManyAsync(await BadSignInAsync(client));
    }

    [Fact]
    public async Task ProblemBody_OfARejection_IsPlainAndHoldsNoPersonalData()
    {
        NewAddress();
        var client = _fixture.CreateClient();
        for (var i = 0; i < 3; i++)
        {
            await BadSignInAsync(client);
        }

        var response = await BadSignInAsync(client);
        var body = await CookieClient.ReadAsync(response);

        Assert.Equal(
            ["code", "status", "title"],
            body.EnumerateObject().Select(p => p.Name).Where(n => n is not "type" and not "traceId").Order(StringComparer.Ordinal));
        Assert.DoesNotContain("@", body.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Object, body.ValueKind);
    }
}
