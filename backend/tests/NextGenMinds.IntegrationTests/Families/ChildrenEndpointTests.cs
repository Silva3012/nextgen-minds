using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class ChildrenEndpointTests(ChildrenApiFixture fixture) : IClassFixture<ChildrenApiFixture>
{
    private static object Body(
        string name = "Sipho",
        string avatar = "create",
        string ageBand = "9-10",
        string pin = "2486") => new { displayName = name, avatar, ageBand, pin };

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, object body) =>
        client.PostAsJsonAsync("/children", body, CancellationToken.None);

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);

    [Fact]
    public async Task AddChild_ValidRequest_Returns201AndAppearsInList()
    {
        using var client = await fixture.CreateSignedInClientAsync();

        var response = await AddAsync(client, Body(name: "  Sipho  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadAsync(response);
        Assert.Equal("Sipho", created.GetProperty("displayName").GetString());
        Assert.Equal("create", created.GetProperty("avatar").GetString());
        Assert.Equal("9-10", created.GetProperty("ageBand").GetString());
        var list = await ReadAsync(await client.GetAsync("/children", CancellationToken.None));
        Assert.Equal(created.GetProperty("id").GetGuid(), Assert.Single(list.EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task ListChildren_SeveralAdded_ReturnsThemInOrderAdded()
    {
        using var client = await fixture.CreateSignedInClientAsync();
        foreach (var name in new[] { "Zed", "Amy", "Mo" })
        {
            Assert.Equal(HttpStatusCode.Created, (await AddAsync(client, Body(name: name))).StatusCode);
        }

        var list = await ReadAsync(await client.GetAsync("/children", CancellationToken.None));

        Assert.Equal(["Zed", "Amy", "Mo"], list.EnumerateArray().Select(c => c.GetProperty("displayName").GetString()));
    }

    [Fact]
    public async Task ListChildren_OtherFamilySignedIn_SeesNoneOfThem()
    {
        using var familyA = await fixture.CreateSignedInClientAsync();
        using var familyB = await fixture.CreateSignedInClientAsync();
        await AddAsync(familyA, Body(name: "Private"));

        var list = await ReadAsync(await familyB.GetAsync("/children", CancellationToken.None));

        Assert.Empty(list.EnumerateArray());
    }

    [Fact]
    public async Task AddChild_SameNameInAnotherFamily_IsAllowed()
    {
        using var familyA = await fixture.CreateSignedInClientAsync();
        using var familyB = await fixture.CreateSignedInClientAsync();
        await AddAsync(familyA, Body(name: "Sam"));

        var response = await AddAsync(familyB, Body(name: "sam"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task AddChild_BodyCarriesAnotherFamilyId_StoresSignedInFamily()
    {
        using var client = await fixture.CreateSignedInClientAsync();
        var me = await ReadAsync(await client.GetAsync("/auth/me", CancellationToken.None));
        var myFamily = me.GetProperty("familyId").GetGuid();
        var otherFamily = Guid.NewGuid();

        var response = await AddAsync(client, new
        {
            displayName = "Sneaky",
            avatar = "build",
            ageBand = "11-12",
            pin = "2486",
            familyId = otherFamily,
        });

        var id = (await ReadAsync(response)).GetProperty("id").GetGuid();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.Children.IgnoreQueryFilters().AsNoTracking().SingleAsync(c => c.Id == id, CancellationToken.None);
        Assert.Equal(myFamily, row.FamilyId);
    }

    [Fact]
    public async Task AddChild_ValidRequest_StoresPinOnlyAsHashAndNeverReturnsIt()
    {
        using var client = await fixture.CreateSignedInClientAsync();

        var response = await AddAsync(client, Body(name: "Hashy", pin: "2486"));

        var createdText = await response.Content.ReadAsStringAsync(CancellationToken.None);
        var listText = await client.GetStringAsync("/children", CancellationToken.None);
        Assert.DoesNotContain("2486", createdText, StringComparison.Ordinal);
        Assert.DoesNotContain("2486", listText, StringComparison.Ordinal);
        Assert.DoesNotContain("pin", createdText, StringComparison.OrdinalIgnoreCase);
        using var created = JsonDocument.Parse(createdText);
        var id = created.RootElement.GetProperty("id").GetGuid();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.Children.IgnoreQueryFilters().AsNoTracking().SingleAsync(c => c.Id == id, CancellationToken.None);
        Assert.NotEqual("2486", row.PinHash);
        Assert.DoesNotContain("2486", row.PinHash, StringComparison.Ordinal);
        Assert.NotEmpty(row.PinHash);
    }

    [Theory]
    [InlineData("", "displayName")]
    [InlineData("   ", "displayName")]
    [InlineData("1234567890123456789012345678901", "displayName")]
    public async Task AddChild_BadName_Returns400OnDisplayName(string name, string field)
    {
        using var client = await fixture.CreateSignedInClientAsync();

        var response = await AddAsync(client, Body(name: name));

        await AssertValidationFieldAsync(response, field);
    }

    [Fact]
    public async Task AddChild_UnknownAvatar_Returns400OnAvatar()
    {
        using var client = await fixture.CreateSignedInClientAsync();

        await AssertValidationFieldAsync(await AddAsync(client, Body(avatar: "dragon")), "avatar");
    }

    [Fact]
    public async Task AddChild_UnknownAgeBand_Returns400OnAgeBand()
    {
        using var client = await fixture.CreateSignedInClientAsync();

        await AssertValidationFieldAsync(await AddAsync(client, Body(ageBand: "5-6")), "ageBand");
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("abcd")]
    public async Task AddChild_PinNotFourDigits_Returns400OnPin(string pin)
    {
        using var client = await fixture.CreateSignedInClientAsync();

        await AssertValidationFieldAsync(await AddAsync(client, Body(pin: pin)), "pin");
    }

    [Theory]
    [InlineData("0000")]
    [InlineData("1234")]
    [InlineData("3210")]
    public async Task AddChild_EasyPin_Returns400WithPinTooEasyCode(string pin)
    {
        using var client = await fixture.CreateSignedInClientAsync();

        var response = await AddAsync(client, Body(pin: pin));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadAsync(response);
        var message = body.GetProperty("errors").GetProperty("pin").EnumerateArray().First().GetString();
        Assert.DoesNotContain("pin_too_easy", message, StringComparison.Ordinal);
        Assert.Equal("pin_too_easy", body.GetProperty("fieldCodes").GetProperty("pin").GetString());
    }

    [Fact]
    public async Task AddChild_ValidationFailure_SavesNothing()
    {
        using var client = await fixture.CreateSignedInClientAsync();

        await AddAsync(client, Body(pin: "1111"));

        var list = await ReadAsync(await client.GetAsync("/children", CancellationToken.None));
        Assert.Empty(list.EnumerateArray());
    }

    [Fact]
    public async Task AddChild_ComposedAndDecomposedAccent_Returns409ChildNameTaken()
    {
        using var client = await fixture.CreateSignedInClientAsync();
        await AddAsync(client, Body(name: "Zo\u00E9"));

        var response = await AddAsync(client, Body(name: "Zoe\u0301"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("child_name_taken", (await ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task AddChild_DuplicateNameIgnoringCaseAndSpaces_Returns409ChildNameTaken()
    {
        using var client = await fixture.CreateSignedInClientAsync();
        await AddAsync(client, Body(name: "Sipho"));

        var response = await AddAsync(client, Body(name: "  sIPHO "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("child_name_taken", (await ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task AddChild_SeventhChild_Returns409ChildLimitReached()
    {
        using var client = await fixture.CreateSignedInClientAsync();
        for (var i = 1; i <= 6; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await AddAsync(client, Body(name: $"Kid {i}"))).StatusCode);
        }

        var response = await AddAsync(client, Body(name: "Kid 7"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("child_limit_reached", (await ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Children_WithoutSession_Return401()
    {
        using var client = fixture.Factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/children", CancellationToken.None)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AddAsync(client, Body())).StatusCode);
    }

    [Fact]
    public async Task OpenApi_DescribesChildrenEndpointsAndChildSummary()
    {
        using var client = fixture.Factory.CreateClient();

        var doc = await ReadAsync(await client.GetAsync("/openapi/v1.json", CancellationToken.None));

        var path = doc.GetProperty("paths").GetProperty("/children");
        Assert.True(path.TryGetProperty("get", out _));
        Assert.True(path.TryGetProperty("post", out _));
        Assert.True(doc.GetProperty("components").GetProperty("schemas").TryGetProperty("ChildSummary", out _));
    }

    private static async Task<JsonElement> AssertValidationFieldAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ReadAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty(field, out var messages), $"expected an error for {field}");
        return messages;
    }
}
