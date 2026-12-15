namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>A child's four pillar levels (always all four: Create, Discover, Engineer, Build) and badges, newest first.</summary>
public sealed record ProgressView(IReadOnlyList<PillarProgress> Pillars, IReadOnlyList<BadgeView> Badges);
