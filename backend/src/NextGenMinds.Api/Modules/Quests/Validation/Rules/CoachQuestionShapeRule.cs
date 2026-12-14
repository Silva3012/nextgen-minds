using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Coach question, shape: not blank, exactly one question, and it ends with "?".
/// (Whether it is short enough, open and free of personal details are other rules.)
/// </summary>
public sealed class CoachQuestionShapeRule : IQuestRule
{
    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();
        for (var i = 0; i < quest.Missions.Count; i++)
        {
            var text = quest.Missions[i].CoachQuestion;
            var path = $"missions[{i}].coachQuestion";
            if (text is not null && string.IsNullOrWhiteSpace(text))
            {
                errors.Add(new(QuestErrorCodes.CoachBlank, "The coach question must not be blank.", path));
            }
        }

        foreach (var (path, text) in CoachQuestions.Of(quest))
        {
            var marks = text.Count(c => c == '?');
            if (marks != 1 || !text.TrimEnd().EndsWith('?'))
            {
                errors.Add(new(
                    QuestErrorCodes.CoachNotOneQuestion,
                    "The coach question must be exactly one question and end with a question mark.",
                    path));
            }
        }

        return errors;
    }
}
