using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class TimeRuleTests
{
    private readonly TimeRule _rule = new();

    [Fact]
    public void Evaluate_JuiceLab_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Fact]
    public void Evaluate_MissionExactlyOneSession_Passes()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Minutes = 45 });

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_MissionLongerThanSession_ReturnsMissionTooLong()
    {
        var quest = QuestFixtures.JuiceLab().WithMission(2, m => m with { Minutes = 46 });

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.TimeMissionTooLong, error.Code);
        Assert.Equal("missions[2].minutes", error.Path);
    }

    [Fact]
    public void Evaluate_MoreSessionsNeededThanPlanned_ReturnsSessionsExceeded()
    {
        var quest = QuestFixtures.JuiceLab() with { Sessions = 5 };

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.TimeSessionsExceeded, error.Code);
        Assert.Equal("sessions", error.Path);
    }

    [Fact]
    public void Evaluate_ShortMissionsShareASession_FitsFewerSessions()
    {
        // Six 15-minute missions pack three to a session: 2 sessions are enough.
        var quest = QuestFixtures.JuiceLab() with { Sessions = 2 };
        quest = quest with { Missions = quest.Missions.Select(m => m with { Minutes = 15 }).ToList() };

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_MissionsOutOfListOrder_PacksInMissionOrder()
    {
        // Order 1..6 with minutes 40,10,40,10,40,10: packed in order needs 6 sessions, never fewer.
        var quest = QuestFixtures.JuiceLab() with { Sessions = 5 };
        var minutes = new[] { 40, 10, 40, 10, 40, 10 };
        quest = quest with { Missions = quest.Missions.Select((m, i) => m with { Minutes = minutes[i] }).Reverse().ToList() };

        Assert.Equal([QuestErrorCodes.TimeSessionsExceeded], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }
}
