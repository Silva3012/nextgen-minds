namespace NextGenMinds.Api.Shared.Privacy;

/// <summary>A child as the export lists them: the profile fields only (never the PIN hash or its lock state).</summary>
public sealed record ExportChild(Guid Id, string DisplayName, string Avatar, string AgeBand, DateTimeOffset CreatedAt);
