namespace NextGenMinds.Api.Shared.Tenancy;

/// <summary>An entity that belongs to one family. The DbContext filters these by the signed-in family.</summary>
public interface ITenantOwned
{
    Guid FamilyId { get; }
}
