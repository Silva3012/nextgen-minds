using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Approval;

/// <summary>Turns a parsed Quest into a parent's approval card.</summary>
internal static class ApprovalMapper
{
    public static PendingApproval ToCard(Guid questId, Guid childId, string childName, Quest quest, DateTimeOffset sentAt)
    {
        var missions = quest.Missions
            .OrderBy(m => m.Order)
            .Select(m => new ApprovalMissionView(m.Order, m.Pillar, m.Title, m.Minutes, CoachFallback.For(m)))
            .ToList();

        return new PendingApproval(
            questId,
            childId,
            childName,
            quest.Title,
            quest.Sessions,
            quest.MinutesPerSession,
            missions.Count,
            quest.EstimatedTotalCostZar,
            quest.AdultSteps,
            quest.SafetyNotes,
            missions,
            sentAt);
    }
}
