using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Quests.Library.Seed;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>S5.3: approved Quests committed in backend/library-seed are loaded at start and offered by the library, and stay out of every family's reach.</summary>
public sealed class LibrarySeedTests(LibrarySeedApiFixture fixture) : IClassFixture<LibrarySeedApiFixture>
{
    private static readonly string[] _picks = ["football", "music", "space"];

    private readonly LibrarySeedApiFixture _fixture = fixture;

    private static readonly Guid _ownerFamily = new("5e1f0000-0000-4000-8000-000000000001");
    private static readonly Guid _ownerChild = new("5e1f0000-0000-4000-8000-000000000002");

    private async Task<Guid> SeededQuestIdAsync()
    {
        await _fixture.WaitForSeedAsync();
        return (await _fixture.ScalarAsync<Guid>($"""SELECT "Id" FROM quests."Quests" WHERE "FamilyId" = '{_ownerFamily}'"""))!;
    }

    private Task<long> CountAsync(string table) =>
        _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM {table} WHERE "FamilyId" = '{_ownerFamily}'""");

    [Fact]
    public async Task Start_FilesInTheSeedFolder_StoreOnlyTheGoodQuestOnceAsApprovedWithItsRequestFacts()
    {
        var questId = await SeededQuestIdAsync();

        Assert.Equal(1, await CountAsync("quests.\"Quests\""));
        Assert.Equal(1, await CountAsync("quests.\"QuestRequests\""));
        Assert.Equal("Approved", await _fixture.ScalarAsync<string>($"""SELECT "Status" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        Assert.Equal(2, await _fixture.ScalarAsync<int>($"""SELECT "SchemaVersion" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        Assert.Equal(1, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "Id" = '{questId}' AND "ApprovedAt" IS NOT NULL AND "LibrarySourceQuestId" IS NULL"""));
        Assert.Equal(
            1,
            await _fixture.ScalarAsync<long>(
                $"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "QuestId" = '{questId}' AND "Interests" = ARRAY['football','music'] AND "Sessions" = 6 AND "MinutesPerSession" = 45 AND "UsedFreeText" = false AND "Status" = 'Ready'"""));
    }

    [Fact]
    public async Task Start_FilesThatFailTheChecks_AreLoggedAsErrorsAndSkippedWithoutStoppingTheApi()
    {
        await _fixture.WaitForSeedAsync();

        var lines = _fixture.Logs.Lines;
        Assert.Contains(lines, l => l.Contains("03-no-discover.json was refused", StringComparison.Ordinal) && l.Contains("pillars.missing", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("04-not-json.json was refused", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("Library seed done: 1 added, 1 already there, 2 refused", StringComparison.Ordinal));
        // The API is up and serving.
        Assert.Equal(HttpStatusCode.OK, (await _fixture.CreateClient().GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task Seed_RunAgain_AddsNothingAndKeepsOneRowPerQuest()
    {
        await _fixture.WaitForSeedAsync();

        await using var scope = _fixture.Services.CreateAsyncScope();
        var again = await scope.ServiceProvider.GetRequiredService<QuestLibrarySeeder>().SeedAsync(CancellationToken.None);

        Assert.Equal(new LibrarySeedResult(0, 2, 2), again);
        Assert.Equal(1, await CountAsync("quests.\"Quests\""));
        Assert.Equal(1, await CountAsync("quests.\"QuestRequests\""));
    }

    [Fact]
    public async Task Seed_TheOwnerFamily_HasNoAdultAndNoChildSoNobodyCanSignInAsIt()
    {
        await _fixture.WaitForSeedAsync();

        Assert.Equal(1, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM families."Families" WHERE "Id" = '{_ownerFamily}'"""));
        Assert.Equal(0, await CountAsync("families.\"Adults\""));
        Assert.Equal(0, await CountAsync("families.\"Children\""));
        Assert.Equal(0, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM families."Children" WHERE "Id" = '{_ownerChild}'"""));
    }

    [Fact]
    public async Task ChildSession_ForTheLibraryOwnersChild_IsRefusedEvenForASignedInParent()
    {
        await _fixture.WaitForSeedAsync();
        var (parent, _, _) = await _fixture.SignUpParentAsync();

        var response = await parent.PostAsync("/auth/child-session", new { childId = _ownerChild, pin = "2486" });

        Assert.False(response.IsSuccessStatusCode);
        Assert.DoesNotContain(parent.Cookies.Keys, name => name.Contains("child", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Tenancy_TheTenantFilter_HidesSeededRowsFromEveryOtherFamilyAndShowsThemToTheirOwner()
    {
        await _fixture.WaitForSeedAsync();
        await using var scope = _fixture.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<AppDbContext>>();

        await using var someFamily = new AppDbContext(options, new FixedUser(Guid.NewGuid()));
        await using var nobody = new AppDbContext(options, new FixedUser(null));
        await using var owner = new AppDbContext(options, new FixedUser(_ownerFamily));

        Assert.Equal(0, await someFamily.StoredQuests.CountAsync());
        Assert.Equal(0, await someFamily.QuestRequests.CountAsync());
        Assert.Equal(0, await nobody.StoredQuests.CountAsync());
        Assert.Equal(1, await owner.StoredQuests.CountAsync());
    }

    [Fact]
    public async Task Parent_AFamilysOwnLists_NeverShowTheSeededQuest()
    {
        await _fixture.WaitForSeedAsync();
        var (parent, _, _) = await _fixture.SignUpParentAsync();

        var approvals = await CookieClient.ReadAsync(await parent.GetAsync("/approvals"));
        var ratings = await CookieClient.ReadAsync(await parent.GetAsync("/parent/ratings"));

        Assert.Equal(0, approvals.GetArrayLength());
        Assert.Equal(0, ratings.GetArrayLength());
    }

    [Fact]
    public async Task Match_AChildWhosePicksCoverTheSeededQuest_IsOfferedItAndCanTakeADraftCopy()
    {
        var seededId = await SeededQuestIdAsync();
        var child = await _fixture.NewChildAsync();

        var match = await child.Client.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody(_picks));

        Assert.Equal(HttpStatusCode.OK, match.StatusCode);
        var offer = await CookieClient.ReadAsync(match);
        Assert.Equal(seededId, offer.GetProperty("libraryQuestId").GetGuid());
        Assert.Equal(["Football", "Music"], offer.GetProperty("interests").EnumerateArray().Select(i => i.GetString()));
        Assert.DoesNotContain(_ownerFamily.ToString(), offer.GetRawText(), StringComparison.OrdinalIgnoreCase);

        var use = await child.Client.PostAsync(
            $"/quest-library/{seededId}/use",
            new { interests = _picks, sessions = 6, minutesPerSession = 45 });

        Assert.Equal(HttpStatusCode.Created, use.StatusCode);
        var copyId = (await CookieClient.ReadAsync(use)).GetProperty("questId").GetGuid();
        // The family's copy is its own Draft: it still needs this family's parent to approve it (rule 4).
        Assert.Equal("Draft", await _fixture.ScalarAsync<string>($"""SELECT "Status" FROM quests."Quests" WHERE "Id" = '{copyId}'"""));
        Assert.Equal(
            1,
            await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "Id" = '{copyId}' AND "LibrarySourceQuestId" = '{seededId}' AND "FamilyId" <> '{_ownerFamily}'"""));
        Assert.Equal("Approved", await _fixture.ScalarAsync<string>($"""SELECT "Status" FROM quests."Quests" WHERE "Id" = '{seededId}'"""));
    }

    [Theory]
    [InlineData("football", 6, 45)]
    [InlineData("football,music", 5, 45)]
    [InlineData("football,music", 6, 30)]
    public async Task Match_PicksOrSessionsThatDoNotCoverTheSeededQuest_GetNoOffer(string picks, int sessions, int minutes)
    {
        await _fixture.WaitForSeedAsync();
        var child = await _fixture.NewChildAsync();

        var match = await child.Client.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody(picks.Split(','), sessions: sessions, minutes: minutes));

        Assert.Equal(HttpStatusCode.NoContent, match.StatusCode);
    }

    [Fact]
    public async Task DeleteFamily_ARealFamilyDeletingItself_LeavesTheSeededQuestInTheLibrary()
    {
        var seededId = await SeededQuestIdAsync();
        var (parent, _, password) = await _fixture.SignUpParentAsync();

        var response = await parent.PostAsync("/families/me/delete", new { password, confirmation = "DELETE" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(1, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "Id" = '{seededId}'"""));
        Assert.Equal(1, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM families."Families" WHERE "Id" = '{_ownerFamily}'"""));
    }

    private sealed class FixedUser(Guid? familyId) : ICurrentUser
    {
        public Guid? AdultId => null;

        public Guid? FamilyId => familyId;

        public Guid? ChildId => null;
    }
}
