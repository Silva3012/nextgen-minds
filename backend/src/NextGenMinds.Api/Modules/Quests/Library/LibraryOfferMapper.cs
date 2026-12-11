using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>Turns a library Quest into the offer the child sees.</summary>
internal static class LibraryOfferMapper
{
    public static LibraryOffer ToOffer(Guid id, Quest quest, IReadOnlyList<string> interestKeys, int sessions, int minutesPerSession) =>
        new(
            id,
            quest.Title,
            [.. interestKeys.Where(QuestInterests.IsKnown).Select(QuestInterests.DisplayWord)],
            sessions,
            minutesPerSession,
            quest.Missions.Count);
}
