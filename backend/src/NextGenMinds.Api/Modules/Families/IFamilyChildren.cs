namespace NextGenMinds.Api.Modules.Families;

/// <summary>What other modules may ask Families about the signed-in family's children. They never query <c>families.Children</c>.</summary>
public interface IFamilyChildren
{
    /// <summary>The first names of the given children, by id. A child who is not in the signed-in family is left out.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IReadOnlyCollection<Guid> childIds, CancellationToken cancellationToken);

    /// <summary>The first names of every child in the signed-in family, by id.</summary>
    Task<IReadOnlyDictionary<Guid, string>> ListNamesAsync(CancellationToken cancellationToken);

    /// <summary>The first name and avatar key of the given children, by id. A child who is not in the signed-in family is left out.</summary>
    Task<IReadOnlyDictionary<Guid, FamilyChild>> GetProfilesAsync(IReadOnlyCollection<Guid> childIds, CancellationToken cancellationToken);
}
