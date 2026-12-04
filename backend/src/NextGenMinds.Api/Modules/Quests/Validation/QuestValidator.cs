using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Validation;

public sealed class QuestValidator(QuestParser parser, IEnumerable<IQuestRule> rules) : IQuestValidator
{
    public Result<Quest, IReadOnlyList<QuestValidationError>> Validate(string json)
    {
        var parsed = parser.Parse(json);
        if (parsed.IsFailure)
        {
            // The other rules need a parsed Quest, so the schema errors are the whole answer.
            return parsed;
        }

        var errors = rules.SelectMany(rule => rule.Evaluate(parsed.Value)).ToList();
        return errors.Count == 0
            ? parsed
            : Result<Quest, IReadOnlyList<QuestValidationError>>.Failure(errors);
    }
}
