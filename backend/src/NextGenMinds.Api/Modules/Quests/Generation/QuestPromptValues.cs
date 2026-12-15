using System.Globalization;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.Api.Modules.Quests.Generation;

/// <summary>
/// Builds the prompt's rule placeholders from the validator's own word lists and limits, so the prompt
/// can never tell the model something different from what the code checks.
/// </summary>
internal static class QuestPromptValues
{
    public static IReadOnlyDictionary<string, string> Create(QuestRuleData data, QuestRulesOptions limits) =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["allowlist"] = string.Join(", ", data.MaterialAllowlist),
            ["blockedTerms"] = string.Join(", ", data.BlockedTerms),
            ["maxTotalCostZar"] = limits.MaxTotalCostZar.ToString(CultureInfo.InvariantCulture),
            ["maxWordsPerStep"] = limits.MaxWordsPerStep.ToString(CultureInfo.InvariantCulture),
            ["maxWordsPerSentence"] = limits.MaxWordsPerSentence.ToString(CultureInfo.InvariantCulture),
            ["maxCoachQuestionWords"] = limits.MaxCoachQuestionWords.ToString(CultureInfo.InvariantCulture),
            ["maxCoachQuestionSentences"] = limits.MaxCoachQuestionSentences.ToString(CultureInfo.InvariantCulture),
            ["coachYesNoOpeners"] = string.Join(", ", data.CoachYesNoOpeners),
            ["coachPersonalDetailTerms"] = string.Join(", ", data.CoachPersonalDetailTerms),
            ["missionKeyMaxLength"] = MissionKeyFormat.MaxLength.ToString(CultureInfo.InvariantCulture),
        };
}
