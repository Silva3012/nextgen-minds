using System.Reflection;
using System.Text.Json;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>
/// Versioned word lists for the Quest rules, loaded once from JSON files embedded in this assembly
/// (<c>Validation/Data/*.v1.json</c>). Editing a list is a data change, not a code change.
/// </summary>
public sealed class QuestRuleData
{
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    public QuestRuleData(
        IReadOnlyCollection<string> materialAllowlist,
        IReadOnlyCollection<string> blockedTerms,
        IReadOnlyCollection<string> knifeTerms,
        IReadOnlyCollection<string> knifeCoverTerms,
        IReadOnlyCollection<string> foodTerms,
        IReadOnlyCollection<string> allergyTerms,
        IReadOnlyCollection<string> englishFunctionWords,
        IReadOnlyCollection<string> xhosaFunctionWords,
        IReadOnlyCollection<string> coachYesNoOpeners,
        IReadOnlyCollection<string> coachPersonalDetailTerms)
    {
        MaterialAllowlist = materialAllowlist;
        BlockedTerms = blockedTerms;
        KnifeTerms = knifeTerms;
        KnifeCoverTerms = knifeCoverTerms;
        FoodTerms = foodTerms;
        AllergyTerms = allergyTerms;
        EnglishFunctionWords = englishFunctionWords;
        XhosaFunctionWords = xhosaFunctionWords;
        CoachYesNoOpeners = coachYesNoOpeners;
        CoachPersonalDetailTerms = coachPersonalDetailTerms;
    }

    public IReadOnlyCollection<string> MaterialAllowlist { get; }

    public IReadOnlyCollection<string> BlockedTerms { get; }

    /// <summary>Words that mean a knife or blade (allowed only with an adult step).</summary>
    public IReadOnlyCollection<string> KnifeTerms { get; }

    /// <summary>Words in an adult step that count as covering a knife.</summary>
    public IReadOnlyCollection<string> KnifeCoverTerms { get; }

    public IReadOnlyCollection<string> FoodTerms { get; }

    /// <summary>Substrings that make a safety note an allergy note.</summary>
    public IReadOnlyCollection<string> AllergyTerms { get; }

    public IReadOnlyCollection<string> EnglishFunctionWords { get; }

    public IReadOnlyCollection<string> XhosaFunctionWords { get; }

    /// <summary>First words that make a yes/no question ("is", "do", "can" ...). A coach question must not start with one.</summary>
    public IReadOnlyCollection<string> CoachYesNoOpeners { get; }

    /// <summary>Phrases that ask a child for personal details ("your name", "address", "school" ...). A coach question must not use them.</summary>
    public IReadOnlyCollection<string> CoachPersonalDetailTerms { get; }

    public static QuestRuleData LoadEmbedded()
    {
        var allowlist = Read<ItemsFile>("allowlist.v1.json");
        var blocked = Read<BlockedFile>("blocked-terms.v1.json");
        var food = Read<FoodFile>("food-terms.v1.json");
        var words = Read<FunctionWordsFile>("function-words.v1.json");
        var coach = Read<CoachQuestionsFile>("coach-questions.v1.json");

        return new QuestRuleData(
            allowlist.Items,
            blocked.BlockedTerms,
            blocked.KnifeTerms,
            blocked.KnifeCoverTerms,
            food.FoodTerms,
            food.AllergyTerms,
            words.English,
            words.IsiXhosa,
            coach.YesNoOpeners,
            coach.PersonalDetailTerms);
    }

    private static T Read<T>(string fileName)
    {
        var resource = $"QuestData/{fileName}";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Embedded Quest rule data '{resource}' is missing.");
        return JsonSerializer.Deserialize<T>(stream, _options)
            ?? throw new InvalidOperationException($"Quest rule data '{fileName}' is empty.");
    }

    private sealed record ItemsFile(int Version, IReadOnlyList<string> Items);

    private sealed record BlockedFile(
        int Version,
        IReadOnlyList<string> BlockedTerms,
        IReadOnlyList<string> KnifeTerms,
        IReadOnlyList<string> KnifeCoverTerms);

    private sealed record FoodFile(int Version, IReadOnlyList<string> FoodTerms, IReadOnlyList<string> AllergyTerms);

    private sealed record CoachQuestionsFile(int Version, IReadOnlyList<string> YesNoOpeners, IReadOnlyList<string> PersonalDetailTerms);

    private sealed record FunctionWordsFile(int Version, IReadOnlyList<string> English, IReadOnlyList<string> IsiXhosa);
}
