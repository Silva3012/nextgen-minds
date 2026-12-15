using NextGenMinds.Api.Modules.Portfolio.Progress;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>
/// A child's whole portfolio page: first name, the four pillar levels, badges (newest first) and projects (newest activity
/// first). No ids of the child or the family.
/// </summary>
public sealed record PortfolioView(
    string ChildName,
    IReadOnlyList<PillarProgress> Pillars,
    IReadOnlyList<BadgeView> Badges,
    IReadOnlyList<PortfolioProjectView> Projects);
