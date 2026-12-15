using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Coach question, length: at most <see cref="QuestRulesOptions.MaxCoachQuestionSentences"/> sentences and
/// <see cref="QuestRulesOptions.MaxCoachQuestionWords"/> words in total. The per-sentence word limit is
/// checked by <see cref="ReadingLevelRule"/>, with the other child-facing text.
/// </summary>
public sealed class CoachQuestionLengthRule(IOptions<QuestRulesOptions> options) : IQuestRule
{
    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var limits = options.Value;
        var errors = new List<QuestValidationError>();
        foreach (var (path, text) in CoachQuestions.Of(quest))
        {
            var sentences = TextAnalysis.Sentences(text).Count;
            if (sentences > limits.MaxCoachQuestionSentences)
            {
                errors.Add(new(
                    QuestErrorCodes.CoachTooManySentences,
                    $"The coach question has {sentences} sentences. Use {limits.MaxCoachQuestionSentences} or fewer.",
                    path));
            }

            var words = TextAnalysis.WordCount(text);
            if (words > limits.MaxCoachQuestionWords)
            {
                errors.Add(new(
                    QuestErrorCodes.CoachTooLong,
                    $"The coach question has {words} words. Keep it to {limits.MaxCoachQuestionWords} words or fewer.",
                    path));
            }
        }

        return errors;
    }
}
