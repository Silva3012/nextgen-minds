using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Coach question, open: it makes the child think, so it cannot be answered yes or no. A sentence that ends
/// with "?" must not start with a yes/no opener (is, are, do, does, can, did, will ...: the list is rule data).
/// </summary>
public sealed class CoachQuestionOpenRule(QuestRuleData data) : IQuestRule
{
    private readonly HashSet<string> _openers = data.CoachYesNoOpeners.Select(TextAnalysis.Normalise).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();
        foreach (var (path, text) in CoachQuestions.Of(quest))
        {
            foreach (var sentence in TextAnalysis.Sentences(text).Where(s => s.TrimEnd().EndsWith('?')))
            {
                var words = TextAnalysis.Words(sentence);
                var first = words.Count > 0 ? words[0] : null;
                if (first is not null && _openers.Contains(first))
                {
                    errors.Add(new(
                        QuestErrorCodes.CoachYesNo,
                        $"The coach question starts with \"{first}\", so it can be answered yes or no. Ask \"why\", \"how\" or \"what would happen if\" instead.",
                        path));
                }
            }
        }

        return errors;
    }
}
