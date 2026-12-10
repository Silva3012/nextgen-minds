using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.Model;

/// <summary>A child in a family. Holds no real credential: only a PIN hash (domain rule 5) and no personal data beyond a first name (rule 6).</summary>
public sealed class Child : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Trimmed, upper-cased display name; the unique key within a family.</summary>
    public string NormalizedDisplayName { get; init; } = string.Empty;

    public string Avatar { get; init; } = string.Empty;

    public string AgeBand { get; init; } = string.Empty;

    public string PinHash { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }
}
