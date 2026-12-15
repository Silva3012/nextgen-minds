namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>One badge rule. Pure: it reads the snapshot and returns the badges earned, each with the time of the fact that earned it.</summary>
public interface IBadgeRule
{
    IReadOnlyList<BadgeView> Evaluate(BadgeSnapshot snapshot);
}
