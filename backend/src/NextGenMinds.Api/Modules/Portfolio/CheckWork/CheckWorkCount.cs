namespace NextGenMinds.Api.Modules.Portfolio.CheckWork;

/// <summary>How many finished missions wait for a parent (not capped, unlike the list).</summary>
public sealed record CheckWorkCount(int Count);
