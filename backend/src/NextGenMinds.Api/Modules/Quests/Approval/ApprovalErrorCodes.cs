namespace NextGenMinds.Api.Modules.Quests.Approval;

/// <summary>Values of the <c>code</c> extension on an approval 404 or 409. A client may recognise these; it never parses the messages.</summary>
public static class ApprovalErrorCodes
{
    public const string QuestNotFound = "quest_not_found";
    public const string QuestNotAwaitingApproval = "quest_not_awaiting_approval";
}
