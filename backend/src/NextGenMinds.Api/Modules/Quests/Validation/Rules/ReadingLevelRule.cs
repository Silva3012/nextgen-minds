using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Rule 7: short steps and short sentences for a 9 to 12 year old. Steps are limited in words;
/// sentences are limited in words in steps, evidence prompts, coach questions and the driving question.
/// </summary>
public sealed class ReadingLevelRule(IOptions<QuestRulesOptions> options) : IQuestRule
{
    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var limits = options.Value;
        var errors = new List<QuestValidationError>();

        CheckSentences(errors, "drivingQuestion", quest.DrivingQuestion, limits.MaxWordsPerSentence);
        for (var m = 0; m < quest.Missions.Count; m++)
        {
            var mission = quest.Missions[m];
            for (var s = 0; s < mission.Steps.Count; s++)
            {
                var path = $"missions[{m}].steps[{s}]";
                var words = TextAnalysis.WordCount(mission.Steps[s]);
                if (words > limits.MaxWordsPerStep)
                {
                    errors.Add(new(
                        QuestErrorCodes.ReadingStepTooLong,
                        $"This step has {words} words. Keep steps to {limits.MaxWordsPerStep} words or fewer.",
                        path));
                }

                CheckSentences(errors, path, mission.Steps[s], limits.MaxWordsPerSentence);
            }

            CheckSentences(errors, $"missions[{m}].evidencePrompt", mission.EvidencePrompt, limits.MaxWordsPerSentence);
            if (mission.CoachQuestion is not null)
            {
                CheckSentences(errors, $"missions[{m}].coachQuestion", mission.CoachQuestion, limits.MaxWordsPerSentence);
            }
        }

        return errors;
    }

    private static void CheckSentences(List<QuestValidationError> errors, string path, string text, int maxWords)
    {
        foreach (var sentence in TextAnalysis.Sentences(text))
        {
            var words = TextAnalysis.WordCount(sentence);
            if (words > maxWords)
            {
                errors.Add(new(
                    QuestErrorCodes.ReadingSentenceTooLong,
                    $"A sentence here has {words} words. Keep sentences to {maxWords} words or fewer.",
                    path));
            }
        }
    }
}
