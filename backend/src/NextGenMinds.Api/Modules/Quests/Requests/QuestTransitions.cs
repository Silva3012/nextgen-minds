namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// The moves a Quest's status may make. A Draft can be sent to a parent or replaced; a Quest awaiting approval can be
/// approved or rejected. Approved, Rejected and Replaced are final.
/// </summary>
public static class QuestTransitions
{
    public static bool CanMove(QuestStatus from, QuestStatus to) => from switch
    {
        QuestStatus.Draft => to is QuestStatus.AwaitingApproval or QuestStatus.Replaced,
        QuestStatus.AwaitingApproval => to is QuestStatus.Approved or QuestStatus.Rejected,
        _ => false,
    };
}
