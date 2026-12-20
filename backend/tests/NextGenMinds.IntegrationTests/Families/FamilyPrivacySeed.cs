using System.Net;
using NextGenMinds.IntegrationTests.Portfolio;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Families;

/// <summary>
/// A family with a bit of everything the export and delete have to cover: a child, an approved Quest, evidence (a photo and a
/// voice note), a reflection, a confirmed mission, a request with "something I noticed" text, a rating, usage events and AI call logs.
/// </summary>
internal sealed class FamilyPrivacySeed
{
    private static readonly string[] _footballAndMusic = ["football", "music"];
    private static readonly string[] _music = ["music"];

    public required QuestRequestApiFixture.ChildLogin Child { get; init; }

    public required Guid FamilyId { get; init; }

    public required Guid QuestId { get; init; }

    public required Guid AssignmentId { get; init; }

    public required string[] MissionKeys { get; init; }

    public required byte[] Photo { get; init; }

    public required byte[] Audio { get; init; }

    public required string NoticedText { get; init; }

    public required string ReflectionText { get; init; }

    public required string RatingComment { get; init; }

    public required Guid PhotoId { get; init; }

    public required Guid AudioId { get; init; }

    public required Guid NoticedRequestId { get; init; }

    /// <summary>A parent's browser: signed in, no child and no kid mode.</summary>
    public async Task<CookieClient> ParentAsync(QuestRequestApiFixture fixture)
    {
        var parent = fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = Child.Email, password = Child.Password })).EnsureSuccessStatusCode();
        return parent;
    }

    /// <summary>Family A: makes the library original (football and music, picked interests only).</summary>
    public static async Task<FamilyPrivacySeed> CreateOriginalAsync(QuestRequestApiFixture fixture, string childName, byte photoFill)
    {
        var child = await fixture.NewChildAsync(childName);
        var (questId, assignmentId) = await fixture.NewAssignmentAsync(child);
        return await FillAsync(fixture, child, questId, assignmentId, photoFill, stars: 5, comment: "Great fun, we loved the juice");
    }

    /// <summary>Family B: takes a copy of another family's library Quest, gets it approved and works on it.</summary>
    public static async Task<FamilyPrivacySeed> CreateCopyOfAsync(QuestRequestApiFixture fixture, string childName, Guid libraryQuestId, byte photoFill)
    {
        var child = await fixture.NewChildAsync(childName);
        var match = await child.Client.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody(_footballAndMusic));
        Assert.Equal(HttpStatusCode.OK, match.StatusCode);
        Assert.Equal(libraryQuestId, (await CookieClient.ReadAsync(match)).GetProperty("libraryQuestId").GetGuid());
        var used = await child.Client.PostAsync(
            $"/quest-library/{libraryQuestId}/use",
            new { interests = _footballAndMusic, sessions = 6, minutesPerSession = 45 });
        Assert.Equal(HttpStatusCode.Created, used.StatusCode);
        var copyId = (await CookieClient.ReadAsync(used)).GetProperty("questId").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{copyId}/send")).StatusCode);
        var parent = fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{copyId}/approve")).StatusCode);
        var lookup = await child.Client.GetAsync($"/assignments/by-quest/{copyId}");
        Assert.Equal(HttpStatusCode.OK, lookup.StatusCode);
        var assignmentId = (await CookieClient.ReadAsync(lookup)).GetProperty("assignmentId").GetGuid();

        return await FillAsync(fixture, child, copyId, assignmentId, photoFill, stars: 4, comment: "Nice, a bit long for us");
    }

    private static async Task<FamilyPrivacySeed> FillAsync(
        QuestRequestApiFixture fixture,
        QuestRequestApiFixture.ChildLogin child,
        Guid questId,
        Guid assignmentId,
        byte fill,
        int stars,
        string comment)
    {
        var evidence = new EvidenceClient(fixture);
        var lookup = await child.Client.GetAsync($"/assignments/{assignmentId}");
        Assert.Equal(HttpStatusCode.OK, lookup.StatusCode);
        string[] keys =
        [
            .. (await CookieClient.ReadAsync(lookup)).GetProperty("missions").EnumerateArray().Select(m => m.GetProperty("key").GetString()!),
        ];

        var photo = EvidenceClient.Bytes(1500, fill);
        var audio = EvidenceClient.AudioBytes("audio/webm", 1200, fill);
        var photoId = await evidence.AddAsync(child.Client, assignmentId, keys[0], bytes: photo);
        // The fixture clock is frozen (and can sit in the future after the D-032 tests move it), so two uploads would share a
        // CreatedAt and the export's "created order" numbering would flip between runs. Move it so photo is always first.
        fixture.Clock.Advance(TimeSpan.FromSeconds(1));
        var audioId = await evidence.AddAsync(child.Client, assignmentId, keys[0], "Audio", "audio/webm", audio);

        var reflection = $"The {child.Name} test found that paper turns brown";
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await child.Client.PutAsync($"/assignments/{assignmentId}/missions/{keys[0]}/reflection", new { text = reflection })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/assignments/{assignmentId}/missions/{keys[0]}/complete")).StatusCode);

        var parent = fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await parent.PostAsync("/parent/check-work/confirm", new { assignmentId, missionKey = keys[0] })).StatusCode);

        var noticed = $"I noticed that {child.Name.ToLowerInvariant()} bees visit purple flowers";
        var request = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(_music, noticed));
        Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);
        var requestId = (await CookieClient.ReadAsync(request)).GetProperty("id").GetGuid();
        await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, requestId);

        // The same as finishing every mission (the mission player has its own tests), so the parent can rate the project.
        await fixture.ExecuteAsync(
            $"""UPDATE missions."QuestAssignments" SET "Status" = 'Completed', "CompletedAt" = '{fixture.Clock.GetUtcNow():O}' WHERE "Id" = '{assignmentId}'""");
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PutAsync($"/quests/{questId}/rating", new { stars, comment })).StatusCode);

        var familyId = await fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM families."Children" WHERE "Id" = '{child.ChildId}'""");
        return new FamilyPrivacySeed
        {
            Child = child,
            FamilyId = familyId,
            QuestId = questId,
            AssignmentId = assignmentId,
            MissionKeys = keys,
            Photo = photo,
            Audio = audio,
            NoticedText = noticed,
            ReflectionText = reflection,
            RatingComment = comment,
            PhotoId = photoId,
            AudioId = audioId,
            NoticedRequestId = requestId,
        };
    }
}
