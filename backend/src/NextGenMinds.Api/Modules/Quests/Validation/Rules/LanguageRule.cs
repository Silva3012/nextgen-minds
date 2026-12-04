using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Rule 8: child-facing text matches <c>language</c>. No AI: all child-facing words are pooled and we measure
/// the share that are common function words (the, and, of ... / kwaye, kodwa, ngoba ...) in each language.
/// The text passes when the chosen language reaches its minimum share and beats the other language.
/// </summary>
public sealed class LanguageRule : IQuestRule
{
    private readonly HashSet<string> _english;
    private readonly HashSet<string> _xhosa;
    private readonly QuestRulesOptions _limits;

    public LanguageRule(QuestRuleData data, IOptions<QuestRulesOptions> options)
    {
        _english = data.EnglishFunctionWords.ToHashSet(StringComparer.Ordinal);
        _xhosa = data.XhosaFunctionWords.ToHashSet(StringComparer.Ordinal);
        _limits = options.Value;
    }

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var words = QuestText.ChildFacing(quest).SelectMany(f => TextAnalysis.Words(f.Text)).ToList();
        if (words.Count == 0)
        {
            return [];
        }

        var englishShare = (double)words.Count(_english.Contains) / words.Count;
        var xhosaShare = (double)words.Count(_xhosa.Contains) / words.Count;

        var (expectedShare, otherShare, minimum, name) = quest.Language == QuestLanguage.English
            ? (englishShare, xhosaShare, _limits.MinEnglishFunctionWordRatio, "English")
            : (xhosaShare, englishShare, _limits.MinXhosaFunctionWordRatio, "isiXhosa");

        return expectedShare >= minimum && expectedShare > otherShare
            ? []
            : [new(QuestErrorCodes.LanguageMismatch, $"The text does not look like {name}, but language says {name}. Write all child-facing text in {name}.", "language")];
    }
}
