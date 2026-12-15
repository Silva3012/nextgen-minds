using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Modules.Quests;

namespace NextGenMinds.Api.Modules.Missions.Player;

internal static class AssignmentViewMapper
{
    public static AssignmentView ToView(
        Guid assignmentId,
        Guid questId,
        AssignmentStatus status,
        QuestMissionContent content,
        IReadOnlySet<string> finishedKeys)
    {
        var states = MissionStates.Compute([.. content.Missions.Select(m => m.Key)], finishedKeys);
        return new AssignmentView(
            assignmentId,
            questId,
            content.Title,
            content.Interests,
            status,
            [.. content.Missions.Select((m, i) => new AssignmentMissionView(
                m.Key, m.Order, m.Pillar, m.Title, m.Steps, m.EvidencePrompt, m.Minutes, m.CoachQuestion, states[i]))]);
    }
}
