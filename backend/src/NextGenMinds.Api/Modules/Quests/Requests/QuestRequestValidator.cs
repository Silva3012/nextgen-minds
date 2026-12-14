using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>The rules for a new Quest request that need no database. Messages are written for a child.</summary>
public sealed class QuestRequestValidator(BlockedTermScreen noticedScreen)
{
    public QuestRequestValidation Validate(CreateQuestRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var codes = new Dictionary<string, string>();

        var picked = request.Interests ?? [];
        var noticed = request.Noticed?.Trim() ?? string.Empty;

        if (picked.Count > QuestInterests.MaxPicked)
        {
            Fail(QuestRequestFields.Interests, $"Pick up to {QuestInterests.MaxPicked} things.", QuestRequestErrorCodes.InterestsTooMany);
        }
        else if (picked.Any(key => key is null || !QuestInterests.IsKnown(key)))
        {
            Fail(QuestRequestFields.Interests, "Pick things from the list.", QuestRequestErrorCodes.InterestUnknown);
        }
        else if (picked.Distinct(StringComparer.Ordinal).Count() != picked.Count)
        {
            Fail(QuestRequestFields.Interests, "Pick each thing only once.", QuestRequestErrorCodes.InterestUnknown);
        }

        if (noticed.Length > QuestRequestBounds.MaxNoticedLength)
        {
            Fail(
                QuestRequestFields.Noticed,
                $"Keep it to {QuestRequestBounds.MaxNoticedLength} letters or less.",
                QuestRequestErrorCodes.NoticedTooLong);
        }
        else if (noticed.Length > 0 && !noticedScreen.IsAllowed(noticed))
        {
            Fail(
                QuestRequestFields.Noticed,
                "Let's try something safer. Tell us about something else you noticed.",
                QuestRequestErrorCodes.NoticedNotAllowed);
        }

        if (picked.Count == 0 && noticed.Length == 0)
        {
            Fail(
                QuestRequestFields.Interests,
                "Pick something you like, or tell us something you noticed.",
                QuestRequestErrorCodes.InterestsRequired);
        }

        if (request.Sessions is < QuestRequestBounds.MinSessions or > QuestRequestBounds.MaxSessions)
        {
            Fail(
                QuestRequestFields.Sessions,
                $"Pick {QuestRequestBounds.MinSessions} to {QuestRequestBounds.MaxSessions} sessions.",
                QuestRequestErrorCodes.SessionsOutOfRange);
        }

        if (request.MinutesPerSession is < QuestRequestBounds.MinMinutesPerSession or > QuestRequestBounds.MaxMinutesPerSession)
        {
            Fail(
                QuestRequestFields.MinutesPerSession,
                $"Pick {QuestRequestBounds.MinMinutesPerSession} to {QuestRequestBounds.MaxMinutesPerSession} minutes.",
                QuestRequestErrorCodes.MinutesOutOfRange);
        }

        return new QuestRequestValidation(errors, codes);

        void Fail(string field, string message, string code)
        {
            errors[field] = [message];
            codes[field] = code;
        }
    }
}
