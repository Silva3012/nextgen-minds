using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// A child's request for a Quest, stored. Not the same type as <see cref="Generation.QuestRequest"/>, which is the
/// identifier-free input of the generation pipeline.
/// </summary>
public sealed class QuestRequestRecord : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    /// <summary>Who asked. Never sent to the model.</summary>
    public Guid ChildId { get; init; }

    /// <summary>The keys of the interests the child picked, for example <c>football</c>.</summary>
    public string[] Interests { get; init; } = [];

    /// <summary>"Something you noticed", as the child typed it. Already screened. Null when empty.</summary>
    public string? NoticedText { get; init; }

    /// <summary>True when <see cref="NoticedText"/> is set. The library may only reuse Quests made without free text (D-025).</summary>
    public bool UsedFreeText { get; init; }

    public int Sessions { get; init; }

    public int MinutesPerSession { get; init; }

    public QuestRequestStatus Status { get; set; }

    /// <summary>The pipeline's stable failure code when <see cref="Status"/> is <see cref="QuestRequestStatus.Failed"/>.</summary>
    public string? FailureCode { get; set; }

    public Guid? QuestId { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
