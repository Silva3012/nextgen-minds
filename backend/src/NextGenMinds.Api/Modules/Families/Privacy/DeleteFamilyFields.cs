namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>Field names in validation errors (match the JSON property names of <see cref="DeleteFamilyRequest"/>) and their <c>fieldCodes</c> values (D-022).</summary>
public static class DeleteFamilyFields
{
    public const string Password = "password";
    public const string Confirmation = "confirmation";

    public const string PasswordIncorrect = "password_incorrect";
    public const string ConfirmationMismatch = "confirmation_mismatch";

    /// <summary>The word the adult must type.</summary>
    public const string ConfirmationWord = "DELETE";

    /// <summary>Spaces around the word are ignored; the letters must match exactly.</summary>
    public static bool IsConfirmed(string? confirmation) =>
        string.Equals(confirmation?.Trim(), ConfirmationWord, StringComparison.Ordinal);
}
