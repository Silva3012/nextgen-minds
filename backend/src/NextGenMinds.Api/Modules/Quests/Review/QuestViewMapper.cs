using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.Api.Modules.Quests.Review;

/// <summary>Turns a parsed Quest into what the project page needs.</summary>
internal static class QuestViewMapper
{
    public static QuestView ToView(
        Guid id,
        QuestStatus status,
        Quest quest,
        IReadOnlyList<string> pickedInterestKeys,
        bool hasNoticedText)
    {
        var missions = quest.Missions
            .OrderBy(m => m.Order)
            .Select(m => new QuestMissionView(m.Key, m.Order, m.Pillar, m.Title, m.Minutes, CoachFallback.For(m)))
            .ToList();

        // The validator guarantees a Show mission; the fallback only keeps the page from breaking on a hand-edited row.
        var showMission = missions.LastOrDefault(m => m.Pillar == Pillar.Show);

        return new QuestView(
            id,
            status,
            quest.Title,
            quest.DrivingQuestion,
            [.. pickedInterestKeys.Where(QuestInterests.IsKnown).Select(QuestInterests.DisplayWord)],
            hasNoticedText,
            quest.Sessions,
            quest.MinutesPerSession,
            missions,
            new QuestShowView(showMission?.Title ?? string.Empty, quest.Show.Audience, quest.Show.Format),
            [.. quest.Materials.Select(m => m.Item)],
            quest.EstimatedTotalCostZar,
            quest.AdultSteps,
            quest.SafetyNotes);
    }
}
