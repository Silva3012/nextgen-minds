using NextGenMinds.Api.Modules.Quests.Generation;

namespace NextGenMinds.Evals;

/// <summary>One fixed request in <c>requests.json</c>: what to ask for, and why it is in the set.</summary>
/// <param name="Id">Short lower-case id; also the Markdown file name and the <c>quest_id</c> in ratings.csv.</param>
/// <param name="Why">One line: what this request is meant to test.</param>
internal sealed record EvalRequest(
    string Id,
    string Why,
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession)
{
    public QuestRequest ToQuestRequest() => new(Interests, Sessions, MinutesPerSession);
}
