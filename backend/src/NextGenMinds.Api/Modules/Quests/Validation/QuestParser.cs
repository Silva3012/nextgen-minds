using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>Rule 1: strict deserialisation plus the supported schema version.</summary>
public sealed class QuestParser
{
    public const int SupportedSchemaVersion = 1;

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
            && (!version.TryGetInt32(out var number) || number != SupportedSchemaVersion))
        {
            return Fail(
                QuestErrorCodes.SchemaUnsupportedVersion,
                $"schemaVersion {version.GetRawText()} is not supported. Use {SupportedSchemaVersion}.",
                "schemaVersion");
        }

        try
        {
            var quest = root.Deserialize<Quest>(QuestJson.Options);
            return quest is null
                ? Fail(QuestErrorCodes.SchemaInvalid, "The Quest JSON is null.", string.Empty)
                : Result<Quest, IReadOnlyList<QuestValidationError>>.Success(quest);
        }
        catch (JsonException ex)
        {
            return Fail(QuestErrorCodes.SchemaInvalid, ex.Message, ToPath(ex.Path));
        }
    }

    private static Result<Quest, IReadOnlyList<QuestValidationError>> Fail(string code, string message, string path) =>
        Result<Quest, IReadOnlyList<QuestValidationError>>.Failure([new QuestValidationError(code, message, path)]);

    // System.Text.Json reports "$.missions[0].pillar"; our paths have no "$" prefix.
    private static string ToPath(string? path) =>
        string.IsNullOrEmpty(path) || path == "$" ? string.Empty : path.TrimStart('$').TrimStart('.');
}
