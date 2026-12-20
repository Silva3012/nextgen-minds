using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>A seed file that passed every check, with the ids it will be stored under.</summary>
/// <param name="QuestId">A hash of the Quest content: the same file always gives the same id, which is what makes seeding idempotent.</param>
/// <param name="RequestId">The id of the request row that carries the matching facts, derived the same way.</param>
internal sealed record SeedCandidate(
    Guid QuestId,
    Guid RequestId,
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession,
    Quest Quest,
    string Content);
