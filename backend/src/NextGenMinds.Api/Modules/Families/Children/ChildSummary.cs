namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>What the API shows of a child. Never includes the PIN or its hash.</summary>
public sealed record ChildSummary(Guid Id, string DisplayName, string Avatar, string AgeBand, DateTimeOffset CreatedAt);
