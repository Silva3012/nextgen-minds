namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>Stable error codes. Never rename one: S0.3's retry prompt and the evals depend on them.</summary>
public static class QuestErrorCodes
{
    public const string SchemaInvalid = "schema.invalid";
    public const string SchemaUnsupportedVersion = "schema.unsupportedVersion";
    public const string SchemaDuplicateMissionKey = "schema.duplicateMissionKey";
    public const string SchemaOrderInvalid = "schema.orderInvalid";
    public const string SchemaNotPositive = "schema.notPositive";
    public const string SchemaNegativeCost = "schema.negativeCost";
    public const string SchemaEmptyList = "schema.emptyList";
    public const string SchemaBlankText = "schema.blankText";
    public const string SchemaUnsupportedAgeBand = "schema.unsupportedAgeBand";

    public const string PillarsMissing = "pillars.missing";
    public const string ShowNotExactlyOne = "show.notExactlyOne";
    public const string ShowNotLast = "show.notLast";

    public const string MaterialsNotAllowed = "materials.notAllowed";
    public const string CostOverLimit = "cost.overLimit";

    public const string ActivityBlocked = "activity.blocked";
    public const string ActivityKnifeWithoutAdult = "activity.knifeWithoutAdult";

    public const string FoodMissingAllergyNote = "food.missingAllergyNote";

    public const string TimeMissionTooLong = "time.missionTooLong";
    public const string TimeSessionsExceeded = "time.sessionsExceeded";

    public const string ReadingStepTooLong = "reading.stepTooLong";
    public const string ReadingSentenceTooLong = "reading.sentenceTooLong";

    public const string SchemaInvalidMissionKey = "schema.invalidMissionKey";

    public const string CoachBlank = "coach.blank";
    public const string CoachNotOneQuestion = "coach.notOneQuestion";
    public const string CoachTooManySentences = "coach.tooManySentences";
    public const string CoachTooLong = "coach.tooLong";
    public const string CoachYesNo = "coach.yesNo";
    public const string CoachPersonalDetails = "coach.personalDetails";

    public const string LanguageMismatch = "language.mismatch";
}
