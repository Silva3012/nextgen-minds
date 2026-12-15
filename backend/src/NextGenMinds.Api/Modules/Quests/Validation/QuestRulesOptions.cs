using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>Numeric limits for the Quest rules. v1 defaults, for Ntsika to tune in configuration.</summary>
public sealed class QuestRulesOptions
{
    public const string SectionName = "Quests:Rules";

    /// <summary>Rule 3: highest allowed estimatedTotalCostZar.</summary>
    [Range(0, 10_000)]
    public decimal MaxTotalCostZar { get; init; } = 50m;

    /// <summary>Rule 7: most words in one mission step.</summary>
    [Range(1, 200)]
    public int MaxWordsPerStep { get; init; } = 25;

    /// <summary>Rule 7: most words in one sentence.</summary>
    [Range(1, 100)]
    public int MaxWordsPerSentence { get; init; } = 15;

    /// <summary>Rule 8: share of words that must be English function words in an English Quest.</summary>
    [Range(0.01, 1.0)]
    public double MinEnglishFunctionWordRatio { get; init; } = 0.15;

    /// <summary>
    /// Rule 8: share of words that must be isiXhosa function words in an isiXhosa Quest.
    /// Lower than English because many isiXhosa function words are prefixes joined to the word.
    /// </summary>
    [Range(0.01, 1.0)]
    public double MinXhosaFunctionWordRatio { get; init; } = 0.05;

    /// <summary>Coach question: most sentences (a question plus at most one short lead-in).</summary>
    [Range(1, 5)]
    public int MaxCoachQuestionSentences { get; init; } = 2;

    /// <summary>Coach question: most words in total.</summary>
    [Range(1, 100)]
    public int MaxCoachQuestionWords { get; init; } = 30;
}
