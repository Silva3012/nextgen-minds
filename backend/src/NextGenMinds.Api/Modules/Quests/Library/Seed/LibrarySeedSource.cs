namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>Where a seed file's Quest came from, for whoever approves it by committing. Never read by the seeder.</summary>
/// <param name="EvalRequestId">The id of the eval request that made it, for example <c>football-music</c>.</param>
/// <param name="Model">The model that wrote it.</param>
/// <param name="GeneratedAtUtc">When the eval run was.</param>
public sealed record LibrarySeedSource(string? EvalRequestId = null, string? Model = null, DateTimeOffset? GeneratedAtUtc = null);
