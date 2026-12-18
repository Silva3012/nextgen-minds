namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>The 429 answers for the Quest limits, one place for every endpoint that can hit them.</summary>
public static class QuestLimitProblems
{
    private const string DailyMessage = "That's all the new projects for today. Come back tomorrow!";

    /// <summary>The problem for a limit failure, or null when <paramref name="kind"/> is not one.</summary>
    public static IResult? For(QuestRequestFailureKind kind) => kind switch
    {
        QuestRequestFailureKind.DailyLimit => Problem(DailyMessage, QuestRequestErrorCodes.DailyLimitReached),
        QuestRequestFailureKind.FamilyDailyLimit => Problem(DailyMessage, QuestRequestErrorCodes.FamilyDailyLimitReached),
        QuestRequestFailureKind.MonthlyCap => Problem(
            "We can't make new projects right now. Please try again next month.",
            QuestRequestErrorCodes.MonthlyCapReached),
        _ => null,
    };

    private static IResult Problem(string title, string code) =>
        Results.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
