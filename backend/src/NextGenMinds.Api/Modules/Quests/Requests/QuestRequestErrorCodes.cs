namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// Values of the <c>fieldCodes</c> extension on a 400 (D-022) and of the <c>code</c> extension on a 404 or 429.
/// A client may recognise these; it never parses the messages.
/// </summary>
public static class QuestRequestErrorCodes
{
    public const string InterestsRequired = "interests_required";
    public const string InterestsTooMany = "interests_too_many";
    public const string InterestUnknown = "interest_unknown";
    public const string NoticedTooLong = "noticed_too_long";
    public const string NoticedNotAllowed = "noticed_not_allowed";
    public const string SessionsOutOfRange = "sessions_out_of_range";
    public const string MinutesOutOfRange = "minutes_out_of_range";

    public const string DailyLimitReached = "daily_limit_reached";
    public const string FamilyDailyLimitReached = "family_daily_limit_reached";
    public const string MonthlyCapReached = "monthly_cap_reached";
    public const string NotFound = "quest_request_not_found";
    public const string QuestNotFound = "quest_not_found";
    public const string QuestNotDraft = "quest_not_draft";
    public const string LibraryQuestNotFound = "library_quest_not_found";
    public const string LibraryQuestInvalid = "library_quest_invalid";

    /// <summary>Failure code stored when the worker hit an unexpected error (not a pipeline failure).</summary>
    public const string Unexpected = "generation.unexpected";
}
