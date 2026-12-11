namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// What a child may ask for. The Quest validator only needs these to be positive and for the missions to fit
/// (a Quest has at least five missions), so these are the request limits; the screen's default is 6 sessions of 45 minutes.
/// </summary>
public static class QuestRequestBounds
{
    public const int DefaultSessions = 6;
    public const int DefaultMinutesPerSession = 45;
    public const int MinSessions = 3;
    public const int MaxSessions = 10;
    public const int MinMinutesPerSession = 15;
    public const int MaxMinutesPerSession = 90;

    /// <summary>Longest "something you noticed", in characters.</summary>
    public const int MaxNoticedLength = 100;
}
