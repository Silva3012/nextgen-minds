namespace NextGenMinds.Api.Modules.Missions;

/// <summary>What other modules may ask Missions to do. They never touch <c>missions.QuestAssignments</c> themselves.</summary>
public interface IQuestAssignments
{
    /// <summary>
    /// Hands an approved Quest to a child in the signed-in family and saves it. It runs on the caller's database
    /// connection, so inside the caller's transaction it commits or rolls back with it. A second assignment for the same
    /// Quest breaks the unique index and throws: callers guard with their own status change first.
    /// It calls SaveChanges on the shared context, so it also saves anything else the caller has tracked.
    /// </summary>
    Task<Guid> CreateAsync(Guid questId, Guid childId, CancellationToken cancellationToken);
}
