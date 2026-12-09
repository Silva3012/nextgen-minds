using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Persistence;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class AuthEndpointTests : IAsyncLifetime
{
    private const string _password = "correct horse battery";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();
    private WebApplicationFactory<Program> _factory = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _factory = AuthTestFactory.Create(_postgres.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task SignUp_WithConsent_Returns201SetsCookieAndMeWorks()
    {
        using var client = _factory.CreateClient();

        var response = await SignUpAsync(client, "thandi@example.com");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("ngm.adult=", StringComparison.Ordinal));
        var session = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.Equal("Thandi", session.GetProperty("displayName").GetString());

        var me = await client.GetAsync("/auth/me", CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meBody = await me.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.Equal(session.GetProperty("adultId").GetGuid(), meBody.GetProperty("adultId").GetGuid());
        Assert.Equal(session.GetProperty("familyId").GetGuid(), meBody.GetProperty("familyId").GetGuid());
    }

    [Fact]
    public async Task SignUp_WithConsent_StoresConsentAndFamily()
    {
        using var client = _factory.CreateClient();
        var before = DateTimeOffset.UtcNow;

        await SignUpAsync(client, "consent@example.com");

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var adult = await db.Users.AsNoTracking().SingleAsync(a => a.Email == "consent@example.com", CancellationToken.None);
        Assert.Equal("2026-12-draft", adult.ConsentVersion);
        Assert.InRange(adult.ConsentGivenAt, before.AddSeconds(-1), DateTimeOffset.UtcNow.AddSeconds(1));
        Assert.Equal(TimeSpan.Zero, adult.ConsentGivenAt.Offset);
        Assert.Equal(1, await db.Families.CountAsync(f => f.Id == adult.FamilyId, CancellationToken.None));
    }

    [Fact]
    public async Task SignUp_WithoutConsent_Returns400ConsentErrorAndSavesNothing()
    {
        using var client = _factory.CreateClient();

        var response = await SignUpAsync(client, "noconsent@example.com", consent: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.True(body.GetProperty("errors").TryGetProperty("consent", out _));
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.Users.AnyAsync(a => a.Email == "noconsent@example.com", CancellationToken.None));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task SignUp_ShortPassword_Returns400PasswordError()
    {
        using var client = _factory.CreateClient();

        var response = await SignUpAsync(client, "short@example.com", password: "123456789");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.True(body.GetProperty("errors").TryGetProperty("password", out _));
    }

    [Fact]
    public async Task SignUp_DuplicateEmail_Returns409EmailTakenAndNoExtraFamily()
    {
        using var client = _factory.CreateClient();
        await SignUpAsync(client, "dup@example.com");

        using var second = _factory.CreateClient();
        var response = await SignUpAsync(second, "DUP@example.com");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.Equal("email_taken", body.GetProperty("code").GetString());
        await using var verify = _factory.Services.CreateAsyncScope();
        var verifyDb = verify.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(await verifyDb.Users.CountAsync(CancellationToken.None), await verifyDb.Families.CountAsync(CancellationToken.None));
    }

    [Fact]
    public async Task SignIn_CorrectPassword_Returns200AndSetsCookie()
    {
        await SignUpAsync(_factory.CreateClient(), "signin@example.com");
        using var client = _factory.CreateClient();

        var response = await SignInAsync(client, "signin@example.com", _password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("ngm.adult=", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/me", CancellationToken.None)).StatusCode);
    }

    [Fact]
    public async Task SignIn_WrongPasswordAndUnknownEmail_ReturnIdenticalProblem()
    {
        await SignUpAsync(_factory.CreateClient(), "known@example.com");
        using var client = _factory.CreateClient();

        var wrongPassword = await SignInAsync(client, "known@example.com", "not the password");
        var unknownEmail = await SignInAsync(client, "nobody@example.com", "not the password");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        var first = await wrongPassword.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        var second = await unknownEmail.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        foreach (var field in new[] { "status", "title", "code" })
        {
            Assert.Equal(first.GetProperty(field).ToString(), second.GetProperty(field).ToString());
        }

        Assert.Equal("invalid_credentials", first.GetProperty("code").GetString());
        Assert.False(wrongPassword.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task SignIn_FiveWrongPasswords_LocksOutEvenWithCorrectPassword()
    {
        await SignUpAsync(_factory.CreateClient(), "lock@example.com");
        using var client = _factory.CreateClient();

        // The fifth failure is the one that trips the lockout.
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var wrong = await SignInAsync(client, "lock@example.com", "wrong password!");
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        var fifth = await SignInAsync(client, "lock@example.com", "wrong password!");
        Assert.Equal(HttpStatusCode.Locked, fifth.StatusCode);

        var locked = await SignInAsync(client, "lock@example.com", _password);

        Assert.Equal(HttpStatusCode.Locked, locked.StatusCode);
        var body = await locked.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.Equal("locked_out", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task SignOut_AfterSignIn_MeReturns401()
    {
        using var client = _factory.CreateClient();
        await SignUpAsync(client, "out@example.com");

        var signOut = await client.PostAsync("/auth/signout", content: null, CancellationToken.None);
        var me = await client.GetAsync("/auth/me", CancellationToken.None);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task SignOut_CopiedCookie_StopsWorking()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero)));
        await SignUpAsync(factory.CreateClient(), "copied@example.com");
        using var client = factory.CreateClient();
        var signIn = await SignInAsync(client, "copied@example.com", _password);
        var cookie = signIn.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("ngm.adult=", StringComparison.Ordinal)).Split(';')[0];

        await client.PostAsync("/auth/signout", content: null, CancellationToken.None);

        using var replay = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        request.Headers.Add("Cookie", cookie);
        var me = await replay.SendAsync(request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task SignUp_EmailWithApostrophe_Returns201()
    {
        using var client = _factory.CreateClient();

        var response = await SignUpAsync(client, "o'brien@example.com");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Me_NotSignedIn_Returns401NotRedirect()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/auth/me", CancellationToken.None);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Cookie_SecondApiInstanceOnSameDatabase_AcceptsIt()
    {
        using var first = _factory.CreateClient();
        var signUp = await SignUpAsync(first, "restart@example.com");
        var cookie = signUp.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("ngm.adult=", StringComparison.Ordinal)).Split(';')[0];

        using var restarted = AuthTestFactory.Create(_postgres.GetConnectionString());
        using var client = restarted.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        request.Headers.Add("Cookie", cookie);
        var me = await client.SendAsync(request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task OpenApi_Always_DescribesAuthEndpointsAndAdultSession()
    {
        using var client = _factory.CreateClient();

        var raw = await client.GetStringAsync("/openapi/v1.json", CancellationToken.None);

        foreach (var expected in new[] { "\"/auth/signup\"", "\"/auth/signin\"", "\"/auth/signout\"", "\"/auth/me\"", "AdultSession", "SignUpRequest", "SignInRequest" })
        {
            Assert.Contains(expected, raw, StringComparison.Ordinal);
        }
    }

    private static Task<HttpResponseMessage> SignUpAsync(
        HttpClient client,
        string email,
        bool consent = true,
        string password = _password) =>
        client.PostAsJsonAsync(
            "/auth/signup",
            new { name = "Thandi", email, password, consent },
            CancellationToken.None);

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/auth/signin", new { email, password }, CancellationToken.None);
}
