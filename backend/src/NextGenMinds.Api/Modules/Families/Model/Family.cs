namespace NextGenMinds.Api.Modules.Families.Model;

/// <summary>The tenant: one household. Everything a family owns carries its Id as FamilyId.</summary>
public sealed class Family
{
    public Guid Id { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
