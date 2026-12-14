using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests;

/// <summary>
/// The coach question for a mission whose Quest has none (a schema v1 Quest, or a library copy of one): one fixed, friendly
/// question per pillar. Written by hand, not by AI, and each one follows the same rules as a generated question
/// (a unit test runs them through the rules).
/// </summary>
public static class CoachFallback
{
    public static string For(Pillar pillar) => pillar switch
    {
        Pillar.Create => "Why did you pick these colours and shapes for your work?",
        Pillar.Discover => "What do you think will happen, and how could you test it?",
        Pillar.Engineer => "Why do you think your build works the way it does?",
        Pillar.Build => "Why would someone want to pay for what you are making?",
        Pillar.Show => "What do you want people to notice first about your work, and why?",
        _ => throw new ArgumentOutOfRangeException(nameof(pillar), pillar, "Unknown pillar."),
    };

    /// <summary>The mission's own coach question when it has one, otherwise the fixed one for its pillar.</summary>
    public static string For(Mission mission) =>
        string.IsNullOrWhiteSpace(mission.CoachQuestion) ? For(mission.Pillar) : mission.CoachQuestion;
}
