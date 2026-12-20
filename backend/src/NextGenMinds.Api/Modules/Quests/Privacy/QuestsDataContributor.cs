using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Quests.Privacy;

/// <summary>
/// The Quests module's part of export and delete (D-031): Quest requests, Quests (library originals included) and the family's
/// ratings. Other families' library copies of a deleted original are their own rows and stay; so do their ratings, which point at
/// the original by id only (no foreign key) so the library simply stops offering it.
/// </summary>
public sealed class QuestsDataContributor(AppDbContext db) : IFamilyDataExporter, IFamilyDataEraser
{
    public int Order => FamilyDataOrder.Quests;

    public async Task ExportAsync(Guid familyId, IFamilyExportWriter writer, CancellationToken cancellationToken)
    {
        var requests = await db.QuestRequests
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.FamilyId == familyId)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        foreach (var group in requests.GroupBy(r => r.ChildId))
        {
            writer.AddChildSection(
                group.Key,
                "questRequests",
                group.Select(r => new ExportedQuestRequest(
                    r.Id,
                    r.Interests,
                    r.NoticedText,
                    r.Sessions,
                    r.MinutesPerSession,
                    r.Status,
                    r.QuestId,
                    r.CreatedAt,
                    r.UpdatedAt)).ToList());
        }

        var quests = await db.StoredQuests
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(q => q.FamilyId == familyId)
            .OrderBy(q => q.CreatedAt)
            .ThenBy(q => q.Id)
            .ToListAsync(cancellationToken);
        foreach (var group in quests.GroupBy(q => q.ChildId))
        {
            writer.AddChildSection(
                group.Key,
                "quests",
                group.Select(q => new ExportedQuest(
                    q.Id,
                    q.QuestRequestId,
                    q.Status,
                    q.CreatedAt,
                    q.SentAt,
                    q.ApprovedAt,
                    q.LibrarySourceQuestId is not null,
                    ReadContent(q.Content))).ToList());
        }

        // The rating's other ids (the original Quest in the library, who rated) are not the family's data and stay out.
        var ratings = await db.QuestRatings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.FamilyId == familyId)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Select(r => new ExportedRating(r.QuestId, r.Stars, r.Comment, r.CreatedAt, r.UpdatedAt))
            .ToListAsync(cancellationToken);
        writer.AddSection("ratings", ratings);
    }

    public async Task<int> DeleteRowsAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var ratings = await db.QuestRatings.IgnoreQueryFilters().Where(r => r.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);

        // Quests before their requests: a Quest has a foreign key to the request that made it.
        var quests = await db.StoredQuests.IgnoreQueryFilters().Where(q => q.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
        var requests = await db.QuestRequests.IgnoreQueryFilters().Where(r => r.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
        return ratings + quests + requests;
    }

    /// <summary>The stored Quest JSON as a value that serialises as JSON, not as an escaped string. Null when the stored text is not JSON.</summary>
    private static JsonElement? ReadContent(string content)
    {
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(content);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
