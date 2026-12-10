namespace NextGenMinds.Api.Shared.Tenancy;

/// <summary>The signed-in adult, and the child logged in on top of them, read from the request's claims.</summary>
public interface ICurrentUser
{
    Guid? AdultId { get; }

    /// <summary>The family of the signed-in adult. Always the adult's claim, also on child endpoints.</summary>
    Guid? FamilyId { get; }

    /// <summary>The logged-in child; only set on endpoints whose policy reads the child session.</summary>
    Guid? ChildId { get; }
}
