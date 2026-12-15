using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Quests;

public sealed partial class QuestMissions(AppDbContext db, QuestParser parser, ILogger<QuestMissions> logger) : IQuestMissions
{
    public async Task<QuestMissionContent?> GetAsync(Guid questId, CancellationToken cancellationToken)
    {
        // The tenant filter limits this to the signed-in family.
        var stored = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Id == questId)
            .Join(db.QuestRequests, q => q.QuestRequestId, r => r.Id, (q, r) => new { q.SchemaVersion, q.Content, r.Interests })
            .FirstOrDefaultAsync(cancellationToken);
        if (stored is null)
        {
            return null;
        }

        var parsed = parser.Parse(stored.Content);
        if (!parsed.IsSuccess)
        {
            LogUnreadable(questId, stored.SchemaVersion);
            return null;
        }

        var quest = parsed.Value;
        return new QuestMissionContent(
            quest.Title,
            [.. stored.Interests.Where(QuestInterests.IsKnown).Select(QuestInterests.DisplayWord)],
            [.. quest.Missions
                .OrderBy(m => m.Order)
                .Select(m => new MissionContent(m.Key, m.Order, m.Pillar, m.Title, m.Steps, m.EvidencePrompt, m.Minutes, CoachFallback.For(m)))]);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Stored Quest {QuestId} (schema {SchemaVersion}) could not be read")]
    private partial void LogUnreadable(Guid questId, int schemaVersion);
}
