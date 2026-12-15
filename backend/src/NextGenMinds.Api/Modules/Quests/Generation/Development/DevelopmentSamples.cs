using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Generation.Development;

/// <summary>
/// The hand-written sample Quests. Each has all four pillars and a final Show mission, household materials only,
/// and evidence of the work (never of the child). The order matters: it breaks ties in the selector.
/// </summary>
internal static class DevelopmentSamples
{
    /// <summary>Food, fashion and the arts. Also the sample for a request that matches nothing and hashes to it.</summary>
    public static DevelopmentSample JuiceLab { get; } = new(
        Title: "Juice Lab: The Fresh Stall",
        DrivingQuestion: "How can you make a juice that people want to buy?",
        Keywords: ["food", "fashion", "music", "drawing", "comics", "stories"],
        Materials: [new("cardboard box", 0), new("paper", 5), new("fruit", 30), new("plastic cups", 10)],
        EstimatedTotalCostZar: 45,
        AdultSteps: ["An adult cuts the fruit with a knife."],
        SafetyNotes: ["Ask about fruit allergies before anyone tastes anything."],
        Missions:
        [
            new(Pillar.Discover, "Taste-test 3 fruits", "Why do you think each fruit should be tasted and scored the same way?", "Take a photo of your score table.", ["fair-testing"],
            [
                "Pick three fruits from your kitchen.",
                "Ask five people to taste each fruit and score it from 1 to 5.",
                "Write the scores in a table.",
            ]),
            new(Pillar.Create, "Design your juice label", "Why do you think a label with these colours would make someone pick your juice?", "Take a photo of your label.", ["design", "colour"],
            [
                "Think of a name for your juice.",
                "Draw a label on paper with colours that match the fruit.",
                "Add a short line that tells people why it is the best.",
            ]),
            new(Pillar.Engineer, "Build a stall from a box", "What could make your stall wobble, and how could you stop that?", "Take a photo of your stall with the cups on it.", ["building", "testing"],
            [
                "Turn the cardboard box on its side to make a counter.",
                "Make a place for the cups so they will not fall over.",
                "Test your stall by putting the cups on it.",
            ]),
            new(Pillar.Build, "Work out your price", "Why would a price that is too low or too high be a problem?", "Take a photo of your price sums.", ["pricing", "profit"],
            [
                "Add up what the fruit and the cups cost.",
                "Decide how many cups of juice you can make.",
                "Choose a price for one cup so that you make a small profit.",
            ]),
            new(Pillar.Build, "Practise your pitch", "Why do you think some reasons will make people want your juice more than others?", "Take a photo of your three reasons.", ["selling", "speaking"],
            [
                "Write three reasons why people should buy your juice.",
                "Say them out loud to a friend or a family member.",
                "Ask what you could say better.",
            ]),
            new(Pillar.Show, "Open your stall", "What did you learn from your customers that you could use next time?", "Take a photo of your stall on market day.", ["presenting", "selling"],
            [
                "Set up your stall where your family can see it.",
                "Pour the juice and tell people about it.",
                "Count how many cups you sold and how much money you made.",
            ]),
        ],
        Show: new ShowPlan("Family market day", "Sell and pitch"));

    /// <summary>Sport and movement.</summary>
    public static DevelopmentSample GoalMachine { get; } = new(
        Title: "Goal Machine: The Home Shootout",
        DrivingQuestion: "How can you build a game that tests who has the best aim?",
        Keywords: ["football", "cricket", "netball", "dance", "cars"],
        Materials: [new("cardboard box", 0), new("paper", 5), new("balloon", 5), new("masking tape", 10), new("string", 5), new("marker", 8)],
        EstimatedTotalCostZar: 33,
        AdultSteps: ["An adult cuts the cardboard box with scissors to make the goal opening."],
        SafetyNotes: ["Play with a soft balloon ball and keep a clear space around the game.", "If anyone tastes or eats food during this project, check for food allergies first."],
        Missions:
        [
            new(Pillar.Discover, "Test how a ball flies", "Why do you think the balloon ball does not fly the same way every time?", "Take a photo of your results table.", ["fair-testing", "measuring"],
            [
                "Mark a start line with masking tape.",
                "Throw a balloon ball ten times from the line.",
                "Measure how far it goes each time and write it in a table.",
            ]),
            new(Pillar.Create, "Design your team badge", "Why do you think a badge needs only two or three colours?", "Take a photo of your badge.", ["design", "colour"],
            [
                "Pick a name for your team.",
                "Draw a badge on paper with two or three colours.",
                "Add a short motto under the badge.",
            ]),
            new(Pillar.Engineer, "Build a goal from a box", "How does the shape of your goal change how easy it is to score?", "Take a photo of your goal with the net.", ["building", "testing"],
            [
                "Turn the cardboard box on its side to make a goal.",
                "Tape string across the opening to make a net.",
                "Test the goal by throwing the balloon ball into it.",
            ]),
            new(Pillar.Build, "Plan your ticket price", "What would happen if you set your ticket price much higher?", "Take a photo of your price sums.", ["pricing", "profit"],
            [
                "Add up what your materials cost.",
                "Decide how many friends could come to play.",
                "Choose a ticket price so that you make a small profit.",
            ]),
            new(Pillar.Build, "Write your game rules", "Why do you think a game needs clear rules before anyone plays?", "Take a photo of your rules.", ["planning", "writing"],
            [
                "Write the rules for your game in five short lines.",
                "Say how many points each goal scores.",
                "Ask a friend if the rules are clear.",
            ]),
            new(Pillar.Show, "Run the shootout", "What would you change about your game to make it fairer next time?", "Take a photo of your game board with the final scores.", ["presenting", "hosting"],
            [
                "Set up your goal and the start line.",
                "Let your guests play three rounds each.",
                "Write the scores on a chart and announce the winner.",
            ]),
        ],
        Show: new ShowPlan("Family shootout day", "Host and score"));

    /// <summary>Nature, animals and gardens.</summary>
    public static DevelopmentSample BirdCafe { get; } = new(
        Title: "Bird Café: The Garden Feeder",
        DrivingQuestion: "How can you build a feeder that brings birds to your garden?",
        Keywords: ["animals", "nature", "birds", "insects", "gardening", "dinosaurs", "oceans", "weather"],
        Materials: [new("plastic bottle", 0), new("string", 5), new("seed", 15), new("paper", 5), new("pencil", 0), new("scissors", 0)],
        EstimatedTotalCostZar: 25,
        AdultSteps: ["An adult cuts the holes in the plastic bottle with scissors."],
        SafetyNotes: ["Wash your hands after you touch the seed or the feeder.", "If anyone tastes or eats food during this project, check for food allergies first."],
        Missions:
        [
            new(Pillar.Discover, "Watch the birds", "Why do you think some birds come near you and others stay away?", "Take a photo of your bird tally chart.", ["observing", "counting"],
            [
                "Sit still in the garden for ten minutes.",
                "Make a mark on paper for each bird you see.",
                "Write down what colour each bird is.",
            ]),
            new(Pillar.Create, "Design your café sign", "Why do you think a bright sign could help birds and people find your café?", "Take a photo of your sign.", ["design", "colour"],
            [
                "Think of a fun name for your bird café.",
                "Draw a sign on paper with bright colours.",
                "Add a picture of the bird you hope to see.",
            ]),
            new(Pillar.Engineer, "Build a bottle feeder", "What could make the feeder swing or tip, and how could you fix it?", "Take a photo of your feeder.", ["building", "testing"],
            [
                "Ask an adult to make two holes in the bottle.",
                "Fill the bottle with seed and tie the string round the neck.",
                "Hang it and check that it stays still in the wind.",
            ]),
            new(Pillar.Build, "Plan your café costs", "How would your costs change if more birds came to feed?", "Take a photo of your cost sums.", ["pricing", "budgeting"],
            [
                "Add up what the bottle and the seed cost.",
                "Work out how many days one bottle of seed lasts.",
                "Write what a month of seed would cost.",
            ]),
            new(Pillar.Build, "Make a visitor menu", "Why do you think different birds like different seeds?", "Take a photo of your menu.", ["planning", "writing"],
            [
                "List the birds that might visit.",
                "Write which seed each bird likes best.",
                "Add a price tag to each seed pack you could sell.",
            ]),
            new(Pillar.Show, "Open the bird café", "What do the birds that visit tell you about your feeder?", "Take a photo of your feeder with its tally chart.", ["presenting", "observing"],
            [
                "Hang your feeder where your family can watch it.",
                "Count the birds that visit in ten minutes.",
                "Tell your family which bird came the most.",
            ]),
        ],
        Show: new ShowPlan("Garden open day", "Show and tell"));

    /// <summary>Space, robots and inventions.</summary>
    public static DevelopmentSample MarsRoverLab { get; } = new(
        Title: "Mars Rover Lab: The Bumpy Trip",
        DrivingQuestion: "How can you build a rover that drives over rough ground?",
        Keywords: ["space", "robots", "inventions", "gaming", "puzzles"],
        Materials: [new("cardboard box", 0), new("bottle cap", 0), new("ice cream stick", 5), new("tape", 5), new("paper", 5), new("string", 5)],
        EstimatedTotalCostZar: 15,
        AdultSteps: ["An adult cuts the cardboard box with scissors to make the rover body."],
        SafetyNotes: ["Keep small parts like bottle caps away from younger children.", "If anyone tastes or eats food during this project, check for food allergies first."],
        Missions:
        [
            new(Pillar.Discover, "Test rough ground", "Why do you think the bottle cap rolls less far on the bumpy track?", "Take a photo of your test table.", ["fair-testing", "measuring"],
            [
                "Make a bumpy track from books and a towel.",
                "Roll a bottle cap over it three times.",
                "Write how far it goes each time in a table.",
            ]),
            new(Pillar.Create, "Design your rover", "What do you think a rover needs to travel over rough ground?", "Take a photo of your rover drawing.", ["design", "colour"],
            [
                "Draw your rover on paper from the side.",
                "Give it a name and a bright colour.",
                "Add a flag and a camera.",
            ]),
            new(Pillar.Engineer, "Build the rover", "Why do you think some parts fall off the rover when it hits a bump?", "Take a photo of your rover on the bumpy track.", ["building", "testing"],
            [
                "Use the box for the body of the rover.",
                "Tape four bottle caps on as wheels.",
                "Pull the rover with string over the bumpy track and fix what falls off.",
            ]),
            new(Pillar.Build, "Cost your mission", "How would your plan change if you had half as much money?", "Take a photo of your cost sums.", ["pricing", "budgeting"],
            [
                "Add up what each part cost.",
                "Decide how many rovers you could make with a small budget.",
                "Choose a fair price for one rover kit.",
            ]),
            new(Pillar.Build, "Plan your launch pitch", "What would make someone want to buy your rover kit?", "Take a photo of your three reasons.", ["selling", "speaking"],
            [
                "Write three reasons why your rover is special.",
                "Say them out loud to a friend or a family member.",
                "Ask what you could say better.",
            ]),
            new(Pillar.Show, "Launch day", "What would you build differently if you made a second rover?", "Take a photo of your rover at the finish line.", ["presenting", "testing"],
            [
                "Set up the bumpy track where your family can see it.",
                "Show how your rover works and tell its story.",
                "Let your family try a drive and count the bumps it beats.",
            ]),
        ],
        Show: new ShowPlan("Family launch day", "Demo and pitch"));

    // Declared last: static initialisers run in order, and these read the samples above.
    public static IReadOnlyList<DevelopmentSample> All { get; } = [JuiceLab, GoalMachine, BirdCafe, MarsRoverLab];
}
