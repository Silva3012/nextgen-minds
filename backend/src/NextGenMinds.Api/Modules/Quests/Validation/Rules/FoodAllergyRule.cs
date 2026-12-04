using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>Rule 5: a Quest that involves food (in its interests or any text) needs a safety note about allergies.</summary>
public sealed class FoodAllergyRule : IQuestRule
{
    private readonly HashSet<string> _foodTerms;
    private readonly IReadOnlyCollection<string> _allergyTerms;

    public FoodAllergyRule(QuestRuleData data)
    {
        _foodTerms = data.FoodTerms.Select(TextAnalysis.Singular).ToHashSet(StringComparer.Ordinal);
        _allergyTerms = data.AllergyTerms.Select(TextAnalysis.Normalise).ToList();
    }

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var involvesFood = QuestText.All(quest)
            .Any(f => TextAnalysis.Words(f.Text).Any(w => _foodTerms.Contains(TextAnalysis.Singular(w))));
        if (!involvesFood)
        {
            return [];
        }

        var hasNote = quest.SafetyNotes
            .Select(TextAnalysis.Normalise)
            .Any(note => _allergyTerms.Any(term => note.Contains(term, StringComparison.Ordinal)));
        return hasNote
            ? []
            : [new(QuestErrorCodes.FoodMissingAllergyNote, "This Quest involves food, so safetyNotes needs an entry about allergies.", "safetyNotes")];
    }
}
