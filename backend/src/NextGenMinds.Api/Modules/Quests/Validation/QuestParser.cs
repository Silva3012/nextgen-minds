using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>Rule 1: strict deserialisation plus the supported schema versions (1 and 2).</summary>
public sealed class QuestParser
{
    /// <summary>The version new Quests are written in.</summary>
    public const int CurrentSchemaVersion = 2;

    /// <summary>The oldest version still read. Stored v1 Quests (and library copies of them) stay v1.</summary>
    public const int OldestSchemaVersion = 1;

    public Result<Quest, IReadOnlyList<QuestValidationError>> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Fail(QuestErrorCodes.SchemaInvalid, "The Quest JSON is empty.", string.Empty);
        }

        JsonElement root;
        try
        {
            root = JsonElement.Parse(json);
        }
        catch (JsonException ex)
        {
            return Fail(QuestErrorCodes.SchemaInvalid, $"The text is not valid JSON: {ex.Message}", string.Empty);
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return Fail(QuestErrorCodes.SchemaInvalid, "The Quest must be a JSON object.", string.Empty);
        }

        if (root.TryGetProperty("schemaVersion", out var version)
            && version.ValueKind == JsonValueKind.Number
            && (!version.TryGetInt32(out var number) || number is < OldestSchemaVersion or > CurrentSchemaVersion))
        {
            return Fail(
                QuestErrorCodes.SchemaUnsupportedVersion,
                $"schemaVersion {version.GetRawText()} is not supported. Use {CurrentSchemaVersion}.",
                "schemaVersion");
        }

        try
        {
            var quest = root.Deserialize<Quest>(QuestJson.Options);
            if (quest is null)
            {
                return Fail(QuestErrorCodes.SchemaInvalid, "The Quest JSON is null.", string.Empty);
            }

            var coachErrors = CheckCoachQuestionPresence(quest);
            return coachErrors.Count == 0
                ? Result<Quest, IReadOnlyList<QuestValidationError>>.Success(quest)
                : Result<Quest, IReadOnlyList<QuestValidationError>>.Failure(coachErrors);
        }
        catch (JsonException ex)
        {
            return Fail(QuestErrorCodes.SchemaInvalid, ex.Message, ToPath(ex.Path));
        }
    }

    // v2 requires a coach question on every mission; v1 has none, so one there is an unknown field.
    private static List<QuestValidationError> CheckCoachQuestionPresence(Quest quest)
    {
        var errors = new List<QuestValidationError>();
        for (var i = 0; i < quest.Missions.Count; i++)
        {
            var has = quest.Missions[i].CoachQuestion is not null;
            if (quest.SchemaVersion >= 2 && !has)
            {
                errors.Add(new(QuestErrorCodes.SchemaInvalid, "coachQuestion is required in schema 2.", $"missions[{i}].coachQuestion"));
            }
            else if (quest.SchemaVersion < 2 && has)
            {
                errors.Add(new(QuestErrorCodes.SchemaInvalid, "coachQuestion is not part of schema 1.", $"missions[{i}].coachQuestion"));
            }
        }

        return errors;
    }

    private static Result<Quest, IReadOnlyList<QuestValidationError>> Fail(string code, string message, string path) =>
        Result<Quest, IReadOnlyList<QuestValidationError>>.Failure([new QuestValidationError(code, message, path)]);

    // System.Text.Json reports "$.missions[0].pillar"; our paths have no "$" prefix.
    private static string ToPath(string? path) =>
        string.IsNullOrEmpty(path) || path == "$" ? string.Empty : path.TrimStart('$').TrimStart('.');
}
