using System.Text.RegularExpressions;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Rule 4: no blocked activity term anywhere in the Quest text (flame, heating, mains power, strong chemicals,
/// strangers, online purchases). A knife is allowed only when an adult step covers it.
/// </summary>
public sealed class BlockedActivitiesRule : IQuestRule
{
    private readonly IReadOnlyList<(string Term, Regex Pattern)> _blocked;
    private readonly IReadOnlyList<Regex> _knife;
    private readonly IReadOnlyList<Regex> _knifeCover;

    public BlockedActivitiesRule(QuestRuleData data)
    {
        _blocked = data.BlockedTerms.Select(t => (t, WholeWord(t))).ToList();
        _knife = data.KnifeTerms.Select(WholeWord).ToList();
        _knifeCover = data.KnifeCoverTerms.Select(WholeWord).ToList();
    }

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();
        // safetyNotes are protective ("keep juice away from the stove"), so they are not scanned.
        var fields = QuestText.InstructionText(quest);

        foreach (var field in fields)
        {
            var text = TextAnalysis.NormaliseForScan(field.Text);
            foreach (var (term, pattern) in _blocked.Where(b => b.Pattern.IsMatch(text)))
            {
                errors.Add(new(
                    QuestErrorCodes.ActivityBlocked,
                    $"\"{term}\" is a blocked activity. Remove it or choose a safer way to do this.",
                    field.Path));
            }
        }

        var adultCoversKnife = quest.AdultSteps
            .Select(TextAnalysis.NormaliseForScan)
            .Any(step => _knifeCover.Any(c => c.IsMatch(step)));
        if (!adultCoversKnife)
        {
            foreach (var field in fields.Where(f => _knife.Any(k => k.IsMatch(TextAnalysis.NormaliseForScan(f.Text)))))
            {
                errors.Add(new(
                    QuestErrorCodes.ActivityKnifeWithoutAdult,
                    "A knife is only allowed when an adultSteps entry says an adult does the cutting.",
                    field.Path));
            }
        }

        return errors;
    }

    private static Regex WholeWord(string term) =>
        new(
            @"(?<![\p{L}\p{N}])" + Regex.Escape(TextAnalysis.NormaliseForScan(term)).Replace(@"\ ", @"\s+", StringComparison.Ordinal) + @"(?:s|es|ed|ing)?(?![\p{L}\p{N}])",
            RegexOptions.CultureInvariant | RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));
}
