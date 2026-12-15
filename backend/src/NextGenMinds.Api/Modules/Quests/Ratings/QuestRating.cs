using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>A family's rating of one of its finished projects. One per family and Quest; saving again replaces it.</summary>
public sealed class QuestRating : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    /// <summary>The family's own Quest row (the one the child worked on).</summary>
    public Guid QuestId { get; init; }

    /// <summary>
    /// The Quest the library offers: the original when <see cref="QuestId"/> is a library copy, else the Quest itself.
    /// Stored so the library can average ratings with no join back to the Quest rows.
    /// </summary>
    public Guid RatedQuestId { get; init; }

    public int Stars { get; set; }

    /// <summary>The parent's words. Only that family sees it; never logged.</summary>
    public string? Comment { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid RatedByUserId { get; set; }
}
