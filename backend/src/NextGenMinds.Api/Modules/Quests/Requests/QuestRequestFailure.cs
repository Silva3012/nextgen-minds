namespace NextGenMinds.Api.Modules.Quests.Requests;

public sealed record QuestRequestFailure(
    QuestRequestFailureKind Kind,
    IReadOnlyDictionary<string, string[]> FieldErrors,
    IReadOnlyDictionary<string, string> FieldCodes)
{
    public static QuestRequestFailure NoChild { get; } = Of(QuestRequestFailureKind.NoChild);

    public static QuestRequestFailure DailyLimit { get; } = Of(QuestRequestFailureKind.DailyLimit);

    public static QuestRequestFailure FamilyDailyLimit { get; } = Of(QuestRequestFailureKind.FamilyDailyLimit);

    public static QuestRequestFailure MonthlyCap { get; } = Of(QuestRequestFailureKind.MonthlyCap);

    public static QuestRequestFailure NotFound { get; } = Of(QuestRequestFailureKind.NotFound);

    public static QuestRequestFailure QuestNotFound { get; } = Of(QuestRequestFailureKind.QuestNotFound);

    public static QuestRequestFailure QuestNotDraft { get; } = Of(QuestRequestFailureKind.QuestNotDraft);

    public static QuestRequestFailure LibraryQuestNotFound { get; } = Of(QuestRequestFailureKind.LibraryQuestNotFound);

    public static QuestRequestFailure LibraryQuestInvalid { get; } = Of(QuestRequestFailureKind.LibraryQuestInvalid);

    public static QuestRequestFailure Invalid(QuestRequestValidation validation) =>
        new(QuestRequestFailureKind.Validation, validation.Errors, validation.Codes);

    private static QuestRequestFailure Of(QuestRequestFailureKind kind) =>
        new(kind, new Dictionary<string, string[]>(), new Dictionary<string, string>());
}
