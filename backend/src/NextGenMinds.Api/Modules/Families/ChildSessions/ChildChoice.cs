namespace NextGenMinds.Api.Modules.Families.ChildSessions;

/// <summary>What the child picker shows: no age band, no PIN data.</summary>
public sealed record ChildChoice(Guid ChildId, string DisplayName, string Avatar);
