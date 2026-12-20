namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>What one seeding pass did.</summary>
/// <param name="Added">New library Quests stored.</param>
/// <param name="AlreadyThere">Files whose Quest was stored by an earlier pass.</param>
/// <param name="Refused">Files that failed a check, or could not be read, and were skipped.</param>
public sealed record LibrarySeedResult(int Added, int AlreadyThere, int Refused);
