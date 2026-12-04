using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>Rule 3: every material is a household item on the allowlist, and the total cost stays within budget.</summary>
public sealed class MaterialsRule : IQuestRule
{
    private readonly HashSet<string> _allowed;
    private readonly decimal _maxTotalCostZar;

    public MaterialsRule(QuestRuleData data, IOptions<QuestRulesOptions> options)
    {
        _allowed = data.MaterialAllowlist.Select(TextAnalysis.NormaliseItem).ToHashSet(StringComparer.Ordinal);
        _maxTotalCostZar = options.Value.MaxTotalCostZar;
    }

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();

        for (var i = 0; i < quest.Materials.Count; i++)
        {
            var item = quest.Materials[i].Item;
            if (!_allowed.Contains(TextAnalysis.NormaliseItem(item)))
            {
                errors.Add(new(
                    QuestErrorCodes.MaterialsNotAllowed,
                    $"\"{item}\" is not on the household materials list. Use a common household or recycled item.",
                    $"materials[{i}].item"));
            }
        }

        if (quest.EstimatedTotalCostZar > _maxTotalCostZar)
        {
            errors.Add(new(
                QuestErrorCodes.CostOverLimit,
                $"estimatedTotalCostZar is R{quest.EstimatedTotalCostZar}, over the R{_maxTotalCostZar} limit.",
                "estimatedTotalCostZar"));
        }

        return errors;
    }
}
