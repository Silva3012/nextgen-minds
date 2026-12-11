namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>The moves a Quest's status may make. Only a Draft can be sent to a parent or replaced.</summary>
public static class QuestTransitions
{
    public static bool CanMove(QuestStatus from, QuestStatus to) =>
        from == QuestStatus.Draft && to is QuestStatus.AwaitingApproval or QuestStatus.Replaced;
}
