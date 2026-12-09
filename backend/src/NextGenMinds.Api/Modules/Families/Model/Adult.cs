using Microsoft.AspNetCore.Identity;

namespace NextGenMinds.Api.Modules.Families.Model;

/// <summary>A parent or guardian. The only kind of user that holds real credentials.</summary>
public sealed class Adult : IdentityUser<Guid>
{
    public Guid FamilyId { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public DateTimeOffset ConsentGivenAt { get; init; }

    public string ConsentVersion { get; init; } = string.Empty;
}
