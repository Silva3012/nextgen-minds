using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>
/// One deterministic check on a parsed Quest. Each rule is its own class registered in DI:
/// a new rule is a new class, never a new branch in <see cref="QuestValidator"/>.
/// </summary>
public interface IQuestRule
{
    /// <summary>Returns every problem this rule finds; an empty list means the Quest passes.</summary>
    IReadOnlyList<QuestValidationError> Evaluate(Quest quest);
}
