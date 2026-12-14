using System.Text.RegularExpressions;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Coach question, privacy: it must not ask for the child's name, address, school, phone, age or a photo of them.
/// Uses the same whole-word scan as the blocked terms (domain rule 6). The blocked terms themselves are checked
/// on this text by <see cref="BlockedActivitiesRule"/>, because the coach question is child-facing Quest text.
/// </summary>
public sealed class CoachQuestionPersonalDetailsRule(QuestRuleData data) : IQuestRule
{
    private readonly IReadOnlyList<(string Term, Regex Pattern)> _terms =
        [.. data.CoachPersonalDetailTerms.Select(term => (term, BlockedTermPattern.Create(term)))];

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();
        foreach (var (path, text) in CoachQuestions.Of(quest))
        {
            var scanned = TextAnalysis.NormaliseForScan(text);
            errors.AddRange(_terms
                .Where(t => t.Pattern.IsMatch(scanned))
                .Select(t => new QuestValidationError(
                    QuestErrorCodes.CoachPersonalDetails,
                    $"The coach question mentions \"{t.Term}\". Never ask a child for personal details. Ask about the work instead.",
                    path)));
        }

        return errors;
    }
}
