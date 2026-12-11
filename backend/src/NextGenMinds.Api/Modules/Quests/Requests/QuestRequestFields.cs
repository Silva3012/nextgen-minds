namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Field names used in validation errors (they match the JSON property names of <see cref="CreateQuestRequest"/>).</summary>
public static class QuestRequestFields
{
    public const string Interests = "interests";
    public const string Noticed = "noticed";
    public const string Sessions = "sessions";
    public const string MinutesPerSession = "minutesPerSession";
}
