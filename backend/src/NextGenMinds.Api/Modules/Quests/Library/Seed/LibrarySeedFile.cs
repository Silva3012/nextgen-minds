using System.Text.Json;
using System.Text.Json.Serialization;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>
/// One file in <c>backend/library-seed</c>: a Quest exactly as generated (schema v2) plus the request facts the library matches on.
/// The eval runner writes this shape to <c>quests/&lt;id&gt;.json</c>, so a chosen file is copied across as it is.
/// </summary>
/// <param name="Interests">The interest keys the Quest was made for, for example <c>football</c>. One to three.</param>
/// <param name="Sessions">The sessions it was made for.</param>
/// <param name="MinutesPerSession">The minutes per session it was made for.</param>
/// <param name="AgeBand">The age band, <c>9-12</c> for now.</param>
/// <param name="Source">Optional note about where it came from. Not used for matching.</param>
/// <param name="Quest">The Quest JSON, untouched. It is validated like a generated one before it is stored.</param>
public sealed record LibrarySeedFile(
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession,
    string AgeBand,
    JsonElement Quest,
    LibrarySeedSource? Source = null)
{
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Builds a seed file from a generated Quest and the request it answered.</summary>
    public static LibrarySeedFile Create(
        IReadOnlyList<string> interests,
        int sessions,
        int minutesPerSession,
        Quest quest,
        LibrarySeedSource? source = null) =>
        new(interests, sessions, minutesPerSession, quest.AgeBand, JsonSerializer.SerializeToElement(quest, QuestJson.Options), source);

    /// <summary>The file text: indented JSON, ready to commit.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, _options) + Environment.NewLine;

    /// <summary>Reads a file's text. A failure says what is wrong in one plain sentence.</summary>
    public static Result<LibrarySeedFile, string> Parse(string json)
    {
        try
        {
            var file = JsonSerializer.Deserialize<LibrarySeedFile>(json, _options);
            return file is null
                ? Result<LibrarySeedFile, string>.Failure("The file is empty.")
                : Result<LibrarySeedFile, string>.Success(file);
        }
        catch (JsonException ex)
        {
            return Result<LibrarySeedFile, string>.Failure($"The file is not a library seed file: {ex.Message}");
        }
    }
}
