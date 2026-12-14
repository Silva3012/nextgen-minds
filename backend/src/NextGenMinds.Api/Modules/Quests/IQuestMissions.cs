namespace NextGenMinds.Api.Modules.Quests;

/// <summary>What other modules may read of a Quest's content. They never query <c>quests.*</c> tables themselves.</summary>
public interface IQuestMissions
{
    /// <summary>
    /// The title, the interests and the missions (in order) of a Quest in the signed-in family. Null when there is no such
    /// Quest, or its stored content cannot be read. It does not check which child the Quest belongs to: the caller does.
    /// </summary>
    Task<QuestMissionContent?> GetAsync(Guid questId, CancellationToken cancellationToken);
}
