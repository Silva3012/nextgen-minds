using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// A generated Quest as stored (D-023): queryable columns plus the whole Quest as <c>jsonb</c>.
/// Not the same type as <see cref="Model.Quest"/>, which is the parsed Quest.
/// </summary>
public sealed class StoredQuest : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    public Guid ChildId { get; init; }

    public Guid QuestRequestId { get; init; }

    public QuestStatus Status { get; set; }

    public string AgeBand { get; init; } = string.Empty;

    public string[] Interests { get; init; } = [];

    /// <summary>The Quest schema version of <see cref="Content"/>. A shape change bumps it and keeps a reader for the old one.</summary>
    public int SchemaVersion { get; init; }

    /// <summary>The Quest as JSON, written with the same options the parser reads with.</summary>
    public string Content { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the child sent it to a parent. Null until then (and for rows sent before this was recorded).</summary>
    public DateTimeOffset? SentAt { get; set; }

    /// <summary>When a parent approved it. Null until then (and for rows approved before this was recorded). The library prefers the newest.</summary>
    public DateTimeOffset? ApprovedAt { get; set; }

    /// <summary>
    /// The library Quest this one is a copy of (S2.4, D-025). Null for an original. Only originals are offered
    /// by the library, so copies never multiply.
    /// </summary>
    public Guid? LibrarySourceQuestId { get; init; }
}
