using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>
/// Holds a seed file to the same bar as a generated Quest (domain rule 4): the Quest schema and every Quest rule, the
/// request-fidelity check (it keeps what was asked for), and the rules for a child's request on the facts the library matches on.
/// The safety review was done in the eval run, and the adult approval is Ntsika committing the file.
/// </summary>
internal sealed class LibrarySeedChecker(
    IQuestValidator questValidator,
    RequestFidelityCheck fidelityCheck,
    QuestRequestValidator requestValidator)
{
    public Result<SeedCandidate, IReadOnlyList<string>> Check(string fileText)
    {
        var parsed = LibrarySeedFile.Parse(fileText);
        if (parsed.IsFailure)
        {
            return Fail([parsed.Error]);
        }

        var file = parsed.Value;
        var problems = new List<string>();
        if (file.AgeBand != QuestLibrary.AgeBand)
        {
            problems.Add($"ageBand must be {QuestLibrary.AgeBand}.");
        }

        var asked = requestValidator.Validate(new CreateQuestRequest(file.Interests, null, file.Sessions, file.MinutesPerSession));
        problems.AddRange(asked.Errors.SelectMany(pair => pair.Value.Select(message => $"{pair.Key}: {message}")));
        if (problems.Count > 0)
        {
            return Fail(problems);
        }

        var validation = questValidator.Validate(file.Quest.GetRawText());
        if (validation.IsFailure)
        {
            return Fail([.. validation.Error.Select(Describe)]);
        }

        var quest = validation.Value;
        var request = new QuestRequest([.. file.Interests.Select(QuestInterests.DisplayWord)], file.Sessions, file.MinutesPerSession, file.AgeBand);
        var fidelity = fidelityCheck.Check(request, quest);
        if (fidelity.Count > 0)
        {
            return Fail([.. fidelity.Select(Describe)]);
        }

        if (quest.AgeBand != file.AgeBand)
        {
            return Fail([$"The Quest's ageBand ({quest.AgeBand}) is not the file's ({file.AgeBand})."]);
        }

        // The stored text is the Quest written back with the same options the parser reads with, as generation stores it.
        var content = JsonSerializer.Serialize(quest, QuestJson.Options);

        // The ids come from the file's own "quest" JSON in compact form, not from the re-serialised Quest, so a later change
        // to the Quest record or the serializer options never gives a loaded file a new id (which would seed it twice).
        var seedKey = JsonNode.Parse(file.Quest.GetRawText())!.ToJsonString(); // Non-null: the validator above parsed it.
        return Result<SeedCandidate, IReadOnlyList<string>>.Success(new SeedCandidate(
            IdFrom("quest", seedKey),
            IdFrom("request", seedKey),
            [.. file.Interests],
            file.Sessions,
            file.MinutesPerSession,
            quest,
            content));
    }

    private static Guid IdFrom(string purpose, string content) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"library-seed:{purpose}:{content}")).AsSpan(0, 16));

    private static string Describe(QuestValidationError error) =>
        error.Path.Length > 0 ? $"[{error.Code}] {error.Path}: {error.Message}" : $"[{error.Code}] {error.Message}";

    private static Result<SeedCandidate, IReadOnlyList<string>> Fail(IReadOnlyList<string> problems) =>
        Result<SeedCandidate, IReadOnlyList<string>>.Failure(problems);
}
