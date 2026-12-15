using System.Text.Encodings.Web;
using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.Api.Modules.Quests.Generation;

/// <summary>
/// Checks that a Quest keeps what was asked for: the same number of sessions, the same minutes per session and the same
/// interests, and is written at the current schema version. The Quest rules only see the Quest, so this lives here, next to <see cref="QuestRequest"/>.
/// </summary>
public sealed class RequestFidelityCheck
{
    public const string UnsupportedVersion = QuestErrorCodes.SchemaUnsupportedVersion;
    public const string SessionsChanged = "request.sessionsChanged";
    public const string MinutesChanged = "request.minutesChanged";
    public const string InterestsChanged = "request.interestsChanged";

    // Keep the characters as typed (no \u escapes) so the model can copy them exactly.
    private static readonly JsonSerializerOptions _listOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public IReadOnlyList<QuestValidationError> Check(QuestRequest request, Quest quest)
    {
        var errors = new List<QuestValidationError>();

        // New Quests are written at the current schema (D-027). The shared validator still reads older versions,
        // because the library re-validates stored Quests, so only the generation path insists on the latest.
        if (quest.SchemaVersion != QuestParser.CurrentSchemaVersion)
        {
            errors.Add(new(
                UnsupportedVersion,
                $"schemaVersion {quest.SchemaVersion} is not supported for a new Quest. Use {QuestParser.CurrentSchemaVersion}, and give every mission a coachQuestion.",
                "schemaVersion"));
        }

        if (quest.Sessions != request.Sessions)
        {
            errors.Add(new(
                SessionsChanged,
                $"The Quest has {quest.Sessions} sessions, but {request.Sessions} were asked for. Use exactly {request.Sessions}.",
                "sessions"));
        }

        if (quest.MinutesPerSession != request.MinutesPerSession)
        {
            errors.Add(new(
                MinutesChanged,
                $"The Quest has {quest.MinutesPerSession} minutes per session, but {request.MinutesPerSession} were asked for. Use exactly {request.MinutesPerSession}.",
                "minutesPerSession"));
        }

        if (!Normalise(quest.Interests).SetEquals(Normalise(request.Interests)))
        {
            errors.Add(new(
                InterestsChanged,
                $"The Quest interests must be exactly the requested ones. They are this JSON array, and each string is one interest: {JsonSerializer.Serialize(request.Interests, _listOptions)}. Copy them exactly as written, one list item each, and do not split or join them.",
                "interests"));
        }

        return errors;
    }

    private static HashSet<string> Normalise(IReadOnlyList<string> interests) =>
        interests.Select(interest => interest.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
