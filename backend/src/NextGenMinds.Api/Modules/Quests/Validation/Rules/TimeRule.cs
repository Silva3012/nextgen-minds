using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Rule 6: each mission fits in one session, and the missions packed in order into sessions
/// (a new session starts when the next mission would not fit) do not need more sessions than planned.
/// </summary>
public sealed class TimeRule : IQuestRule
{
    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();

        for (var i = 0; i < quest.Missions.Count; i++)
        {
            if (quest.Missions[i].Minutes > quest.MinutesPerSession)
            {
                errors.Add(new(
                    QuestErrorCodes.TimeMissionTooLong,
                    $"Mission {quest.Missions[i].Key} takes {quest.Missions[i].Minutes} minutes, but a session is {quest.MinutesPerSession} minutes.",
                    $"missions[{i}].minutes"));
            }
        }

        var sessionsNeeded = 0;
        var usedInSession = 0;
        foreach (var mission in quest.Missions.OrderBy(m => m.Order))
        {
            if (sessionsNeeded == 0 || usedInSession + mission.Minutes > quest.MinutesPerSession)
            {
                sessionsNeeded++;
                usedInSession = 0;
            }

            usedInSession += mission.Minutes;
        }

        if (sessionsNeeded > quest.Sessions)
        {
            errors.Add(new(
                QuestErrorCodes.TimeSessionsExceeded,
                $"The missions need {sessionsNeeded} sessions, but the Quest has {quest.Sessions}.",
                "sessions"));
        }

        return errors;
    }
}
