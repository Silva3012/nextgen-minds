using System.Globalization;
using System.Text;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace D010.ProviderSpike;

/// <summary>
/// Spike prompt (v0). The same text goes to every provider. S0.3 turns this into prompts/quest-generator/v1.md.
/// The word lists come from the validator's own data, so the model is told exactly what the code checks.
/// </summary>
internal static class QuestPrompt
{
    public static string System(QuestRuleData data, QuestRulesOptions limits)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You design hands-on projects called Quests for children aged 9 to 12 in South Africa, for the NextGen Minds app.");
        sb.AppendLine("A child does a Quest at home with cheap household things, over a few sessions, and ends by showing the work to someone.");
        sb.AppendLine("Reply with one JSON object that matches the Quest schema, and nothing else.");
        sb.AppendLine();
        sb.AppendLine("Code checks every rule below. A Quest that breaks any rule is rejected.");
        sb.AppendLine("1. schemaVersion is 1. ageBand is \"9-12\". Copy language, interests, sessions and minutesPerSession from the request.");
        sb.AppendLine("2. Missions: at least one mission for each pillar: Create (art and design), Discover (science: observe, test, measure), Engineer (technology: design, build, test and improve a thing), Build (business: customers, prices, selling, planning). Then exactly one final mission with pillar \"Show\", last by order. order is 1, 2, 3 ...; key is \"m1\", \"m2\" ...");
        sb.AppendLine(CultureInfo.InvariantCulture, $"3. Materials: use only items from this list, spelled exactly as written, in English even in an isiXhosa Quest: {string.Join(", ", data.MaterialAllowlist)}. estimatedTotalCostZar is the sum of the material costs and at most {limits.MaxTotalCostZar}. Use 0 for things most homes already have.");
        sb.AppendLine(CultureInfo.InvariantCulture, $"4. Never use any of these words anywhere in the Quest, not even to say \"don't\": {string.Join(", ", data.BlockedTerms)}. A knife may appear only if an adultSteps entry says an adult does the cutting.");
        sb.AppendLine("5. If the Quest involves food or drink, add a safetyNotes entry about checking for allergies first.");
        sb.AppendLine("6. Each mission's minutes are at most minutesPerSession. Done in order, the missions fit in the number of sessions (short missions can share a session).");
        sb.AppendLine(CultureInfo.InvariantCulture, $"7. Reading level: each step has at most {limits.MaxWordsPerStep} words and each sentence at most {limits.MaxWordsPerSentence} words. Short sentences, plain words.");
        sb.AppendLine("8. Language: if language is \"xh\", write all text in isiXhosa: title, drivingQuestion, mission titles, steps, evidencePrompt, adultSteps, safetyNotes and show. If \"en\", write it in English. skills are short English tags such as \"fair-testing\".");
        sb.AppendLine("9. The child makes the work. Steps tell the child what to do and make. Never write the drawing, story, song, jingle, slogan or pitch for them.");
        sb.AppendLine("10. evidencePrompt asks for a photo or short audio recording of the work, never of the child's face.");
        return sb.ToString();
    }

    public static string Request(SpikeRequest request)
    {
        var language = request.Language == "xh" ? "xh (isiXhosa)" : "en (English)";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Make a Quest.\nlanguage: {language}\ninterests: {string.Join("; ", request.Interests)}\nsessions: {request.Sessions}\nminutesPerSession: {request.MinutesPerSession}");
    }

    public static string Retry(IReadOnlyList<QuestValidationError> errors)
    {
        var sb = new StringBuilder("The checks rejected your Quest. Fix every problem below and reply with the whole corrected Quest as JSON.\n");
        foreach (var e in errors)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"- [{e.Code}] {(e.Path.Length > 0 ? e.Path + ": " : string.Empty)}{e.Message}");
        }

        return sb.ToString();
    }
}
