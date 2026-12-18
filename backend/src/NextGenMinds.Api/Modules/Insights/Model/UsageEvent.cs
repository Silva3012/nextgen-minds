using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Insights.Model;

/// <summary>
/// One thing that happened, for pilot numbers (D-030). Ids and a kind only: no text, no names. It is tenant-owned like the
/// facts it counts, so any reader that forgets the family still sees only its own; the pilot-wide counts are read with
/// the query filter off (plain SQL, as the pilot queries are), the same way the background workers read.
/// </summary>
public sealed class UsageEvent : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    /// <summary>The child it is about, when a child did it or it is about their project.</summary>
    public Guid? ChildId { get; init; }

    public UsageEventKind Kind { get; init; }

    /// <summary>The Quest, assignment or evidence the event is about (see <see cref="UsageEventKind"/>). Only an id: it belongs to another module.</summary>
    public Guid? SubjectId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }
}
