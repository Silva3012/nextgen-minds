namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>
/// What Quests needs to know about finished projects. Quests owns this abstraction and the Missions module implements it
/// (it owns the assignments), so Quests never queries <c>missions.*</c> and the ratings code never names a Missions type.
/// Limited to the signed-in family by the tenant filter.
/// </summary>
public interface IFinishedProjects
{
    /// <summary>The family's projects with every mission finished, one per Quest.</summary>
    Task<IReadOnlyList<FinishedProject>> ListAsync(CancellationToken cancellationToken);

    /// <summary>When the family's project for this Quest was finished, or null when it is not (or there is none).</summary>
    Task<DateTimeOffset?> FinishedAtAsync(Guid questId, CancellationToken cancellationToken);
}

/// <summary>A finished project: the Quest, the child who did it and when the last mission was finished.</summary>
public sealed record FinishedProject(Guid QuestId, Guid ChildId, DateTimeOffset FinishedAt);
