namespace NextGenMinds.Api.Shared.Tenancy;

/// <summary>The signed-in adult, read from the request's claims.</summary>
public interface ICurrentUser
{
    Guid? AdultId { get; }

    Guid? FamilyId { get; }
}
