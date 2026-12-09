namespace NextGenMinds.Api.Modules.Families.Auth;

public static class PasswordPolicy
{
    public const int MinLength = 10;

    /// <summary>Upper bound so a huge password cannot be used to make hashing expensive.</summary>
    public const int MaxLength = 128;
}
