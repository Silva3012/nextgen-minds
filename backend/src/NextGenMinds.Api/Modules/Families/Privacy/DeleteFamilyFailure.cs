namespace NextGenMinds.Api.Modules.Families.Privacy;

public enum DeleteFamilyFailureKind
{
    /// <summary>Nobody is signed in, or the adult no longer exists.</summary>
    NotSignedIn,

    /// <summary>The password or the confirmation word is wrong (see <see cref="DeleteFamilyFailure.FieldCodes"/>).</summary>
    Validation,

    /// <summary>Too many wrong passwords; the account is locked for a while (same lock as sign-in).</summary>
    LockedOut,
}

public sealed record DeleteFamilyFailure(
    DeleteFamilyFailureKind Kind,
    IReadOnlyDictionary<string, string[]> FieldErrors,
    IReadOnlyDictionary<string, string> FieldCodes)
{
    public static DeleteFamilyFailure NotSignedIn { get; } = Of(DeleteFamilyFailureKind.NotSignedIn);

    public static DeleteFamilyFailure LockedOut { get; } = Of(DeleteFamilyFailureKind.LockedOut);

    public static DeleteFamilyFailure Invalid(
        IReadOnlyDictionary<string, string[]> fieldErrors,
        IReadOnlyDictionary<string, string> fieldCodes) =>
        new(DeleteFamilyFailureKind.Validation, fieldErrors, fieldCodes);

    private static DeleteFamilyFailure Of(DeleteFamilyFailureKind kind) =>
        new(kind, new Dictionary<string, string[]>(), new Dictionary<string, string>());
}
