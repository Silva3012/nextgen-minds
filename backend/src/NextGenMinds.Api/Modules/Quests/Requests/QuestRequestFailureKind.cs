namespace NextGenMinds.Api.Modules.Quests.Requests;

public enum QuestRequestFailureKind
{
    Validation,
    NoChild,
    DailyLimit,
    FamilyDailyLimit,
    MonthlyCap,
    NotFound,
    QuestNotFound,
    QuestNotDraft,
    LibraryQuestNotFound,
    LibraryQuestInvalid,
}
