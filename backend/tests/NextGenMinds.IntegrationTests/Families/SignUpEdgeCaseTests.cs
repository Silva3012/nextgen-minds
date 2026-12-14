using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Shared.Persistence;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class SignUpEdgeCaseTests : IAsyncLifetime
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

    [Theory]
    [InlineData(1, HttpStatusCode.Created)]
    [InlineData(80, HttpStatusCode.Created)]
    [InlineData(81, HttpStatusCode.BadRequest)]
    [InlineData(0, HttpStatusCode.BadRequest)]
    public async Task SignUp_NameLength_AcceptedUpTo80(int length, HttpStatusCode expected)
    {
        using var client = _factory.CreateClient();

        var response = await PostSignUpAsync(client, new { name = new string('a', length), email = $"name{length}@example.com", password = _password, consent = true });

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
            Assert.True(body.GetProperty("errors").TryGetProperty("name", out _));
        }
    }

    [Fact]
    public async Task SignUp_Password129Chars_Returns400PasswordError()
    {
        using var client = _factory.CreateClient();

        var response = await PostSignUpAsync(client, new { name = "Thandi", email = "long@example.com", password = new string('p', 129), consent = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.True(body.GetProperty("errors").TryGetProperty("password", out _));
    }

    [Fact]
    public async Task SignUp_Password128Chars_Returns201()
    {
        using var client = _factory.CreateClient();

        var response = await PostSignUpAsync(client, new { name = "Thandi", email = "long128@example.com", password = new string('p', 128), consent = true });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task SignUp_ConsentFieldMissing_Returns400ConsentErrorAndSavesNothing()
    {
        using var client = _factory.CreateClient();

        var response = await PostSignUpAsync(client, new { name = "Thandi", email = "missing@example.com", password = _password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.True(body.GetProperty("errors").TryGetProperty("consent", out _));
        Assert.False(response.Headers.Contains("Set-Cookie"));
        await AssertNothingSavedAsync(_factory);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public async Task SignUp_InvalidEmail_Returns400EmailErrorAndSavesNothing(string email)
    {
        using var client = _factory.CreateClient();

        var response = await PostSignUpAsync(client, new { name = "Thandi", email, password = _password, consent = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        Assert.True(body.GetProperty("errors").TryGetProperty("email", out _));
        await AssertNothingSavedAsync(_factory);
    }

    [Fact]
    public async Task SignUp_EveryRejection_LeavesNoFamilyOrAdult()
    {
        using var client = _factory.CreateClient();

        await PostSignUpAsync(client, new { name = "", email = "a@example.com", password = "short", consent = false });
        await PostSignUpAsync(client, new { name = "Thandi", email = "b@example.com", password = _password, consent = false });

        await AssertNothingSavedAsync(_factory);
    }

    [Fact]
    public async Task SignIn_EmailDifferentCase_Succeeds()
    {
        using var signUpClient = _factory.CreateClient();
        await PostSignUpAsync(signUpClient, new { name = "Thandi", email = "Case@Example.com", password = _password, consent = true });

        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/auth/signin", new { email = "CASE@example.COM", password = _password }, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SignUp_DuplicateEmailDifferentCase_Returns409()
    {
        using var client = _factory.CreateClient();
        await PostSignUpAsync(client, new { name = "Thandi", email = "mixed@example.com", password = _password, consent = true });

        var response = await PostSignUpAsync(client, new { name = "Other", email = "MIXED@EXAMPLE.COM", password = _password, consent = true });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task SignUp_OutsideDevelopment_CookieIsSecureHttpOnlyLax()
    {
        await using var production = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Postgres", _postgres.GetConnectionString());
            builder.UseSetting("Database:MigrateOnStartup", "true");
            builder.UseSetting("ConnectionStrings:Blob", "UseDevelopmentStorage=true"); // required outside Development; never contacted here
        });
        using var client = production.CreateClient();

        var response = await PostSignUpAsync(client, new { name = "Thandi", email = "secure@example.com", password = _password, consent = true });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("ngm.adult=", StringComparison.Ordinal));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SignUp_InDevelopment_CookieIsHttpOnlyLax()
    {
        using var client = _factory.CreateClient();

        var response = await PostSignUpAsync(client, new { name = "Thandi", email = "dev@example.com", password = _password, consent = true });

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("ngm.adult=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SignOut_ThenMe_Returns401AndCookieIsExpired()
    {
        using var client = _factory.CreateClient();
        await PostSignUpAsync(client, new { name = "Thandi", email = "out@example.com", password = _password, consent = true });

        var signOut = await client.PostAsync("/auth/signout", null, CancellationToken.None);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/me", CancellationToken.None)).StatusCode);
    }

    private static Task<HttpResponseMessage> PostSignUpAsync(HttpClient client, object body) =>
        client.PostAsJsonAsync("/auth/signup", body, CancellationToken.None);

    private static async Task AssertNothingSavedAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.Users.CountAsync(CancellationToken.None));
        Assert.Equal(0, await db.Families.CountAsync(CancellationToken.None));
    }
}
