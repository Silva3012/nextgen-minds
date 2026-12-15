using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Coach question, open: it makes the child think, so it cannot be answered yes or no. A sentence that ends
/// with "?" must not start with a yes/no opener (is, are, do, does, can, did, isn't, don't ...: the list is rule data). One leading
/// filler word (so, and, now, then, okay, well) is skipped first.
/// </summary>
public sealed class CoachQuestionOpenRule(QuestRuleData data) : IQuestRule
{
    // One leading filler word is skipped, so "So, can you...?" is read as "can you...?".
    private static readonly HashSet<string> _fillers = new(["so", "and", "now", "then", "okay", "well"], StringComparer.Ordinal);

    private readonly HashSet<string> _openers = data.CoachYesNoOpeners.Select(TextAnalysis.Normalise).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();
        foreach (var (path, text) in CoachQuestions.Of(quest))
        {
            foreach (var sentence in TextAnalysis.Sentences(text).Where(s => s.TrimEnd().EndsWith('?')))
            {
                var words = TextAnalysis.Words(sentence);
                var start = words.Count > 1 && _fillers.Contains(words[0]) ? 1 : 0;
                var first = words.Count > start ? words[start] : null;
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
