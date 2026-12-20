namespace NextGenMinds.Api.Shared.Tenancy;

/// <summary>
/// A save was about to create rows for a family that has been deleted (D-031, D-032). Nothing was written.
/// The API answers 401 (the session belongs to an account that is gone); the quest worker treats it as "the family left".
/// </summary>
public sealed class FamilyNoLongerExistsException : Exception
{
    public FamilyNoLongerExistsException()
        : base("The family no longer exists, so no rows were created for it.")
    {
    }

    public FamilyNoLongerExistsException(string message)
        : base(message)
    {
    }

    public FamilyNoLongerExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
