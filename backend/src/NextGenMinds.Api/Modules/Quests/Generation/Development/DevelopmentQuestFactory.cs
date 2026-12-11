using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.Api.Modules.Quests.Generation.Development;

/// <summary>
/// Builds the one known-good Quest the development provider returns (the "Juice Lab" Quest from the S0.2 fixtures), shaped to the request:
/// same interests, sessions and minutes. Missions are half a session long, so two share a session and any request of three sessions or more fits.
/// </summary>
internal static class DevelopmentQuestFactory
{
    public static Quest Create(QuestDraftRequest request)
    {
        var minutes = Math.Max(1, request.MinutesPerSession / 2);

        return new Quest(
            SchemaVersion: 1,
            Title: "Juice Lab: The Fresh Stall",
            DrivingQuestion: "How can you make a juice that people want to buy?",
            AgeBand: request.AgeBand,
            Language: QuestLanguage.English,
            Interests: request.Interests,
            Sessions: request.Sessions,
            MinutesPerSession: request.MinutesPerSession,
            Materials:
            [
                new Material("cardboard box", 0),
                new Material("paper", 5),
                new Material("fruit", 30),
                new Material("plastic cups", 10),
            ],
            EstimatedTotalCostZar: 45,
            AdultSteps: ["An adult cuts the fruit with a knife."],
            SafetyNotes: ["Ask about fruit allergies before anyone tastes anything."],
            Missions:
            [
                Mission(1, Pillar.Discover, "Taste-test 3 fruits", minutes, "Take a photo of your score table.", ["fair-testing"],
                    "Pick three fruits from your kitchen.",
                    "Ask five people to taste each fruit and score it from 1 to 5.",
                    "Write the scores in a table."),
                Mission(2, Pillar.Create, "Design your juice label", minutes, "Take a photo of your label.", ["design", "colour"],
                    "Think of a name for your juice.",
                    "Draw a label on paper with colours that match the fruit.",
                    "Add a short line that tells people why it is the best."),
                Mission(3, Pillar.Engineer, "Build a stall from a box", minutes, "Take a photo of your stall with the cups on it.", ["building", "testing"],
                    "Turn the cardboard box on its side to make a counter.",
                    "Make a place for the cups so they will not fall over.",
                    "Test your stall by putting the cups on it."),
                Mission(4, Pillar.Build, "Work out your price", minutes, "Take a photo of your price sums.", ["pricing", "profit"],
                    "Add up what the fruit and the cups cost.",
                    "Decide how many cups of juice you can make.",
                    "Choose a price for one cup so that you make a small profit."),
                Mission(5, Pillar.Build, "Practise your pitch", minutes, "Take a photo of your three reasons.", ["selling", "speaking"],
                    "Write three reasons why people should buy your juice.",
                    "Say them out loud to a friend or a family member.",
                    "Ask what you could say better."),
                Mission(6, Pillar.Show, "Open your stall", minutes, "Take a photo of your stall on market day.", ["presenting", "selling"],
                    "Set up your stall where your family can see it.",
                    "Pour the juice and tell people about it.",
                    "Count how many cups you sold and how much money you made."),
            ],
            Show: new ShowPlan("Family market day", "Sell and pitch"));
    }

    private static Mission Mission(
        int order,
        Pillar pillar,
        string title,
        int minutes,
        string evidencePrompt,
        string[] skills,
        params string[] steps) =>
        new($"m{order}", order, pillar, title, steps, evidencePrompt, skills, minutes);
}
