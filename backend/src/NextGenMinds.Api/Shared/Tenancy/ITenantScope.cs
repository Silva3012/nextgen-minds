namespace NextGenMinds.Api.Shared.Tenancy;

/// <summary>Implemented by a DbContext so the tenant query filter can read the current family.</summary>
public interface ITenantScope
{
    /// <summary>The signed-in family, or null when nobody is signed in (the filter then matches nothing).</summary>
    Guid? CurrentFamilyId { get; }
}
