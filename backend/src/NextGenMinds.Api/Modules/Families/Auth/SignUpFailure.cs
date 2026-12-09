namespace NextGenMinds.Api.Modules.Families.Auth;

public enum SignUpFailureKind
{
    Validation,
    EmailTaken,
}

public sealed record SignUpFailure(SignUpFailureKind Kind, IReadOnlyDictionary<string, string[]> FieldErrors)
{
    public static SignUpFailure Invalid(IReadOnlyDictionary<string, string[]> fieldErrors) =>
        new(SignUpFailureKind.Validation, fieldErrors);

    public static SignUpFailure EmailTaken { get; } =
        new(SignUpFailureKind.EmailTaken, new Dictionary<string, string[]>());
}
