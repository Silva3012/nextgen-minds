namespace NextGenMinds.Api.Modules.Families.Children;

public sealed record ChildFailure(
    ChildFailureKind Kind,
    IReadOnlyDictionary<string, string[]> FieldErrors,
    IReadOnlyDictionary<string, string> FieldCodes)
{
    public static ChildFailure NameTaken { get; } = Of(ChildFailureKind.NameTaken);

    public static ChildFailure LimitReached { get; } = Of(ChildFailureKind.LimitReached);

    public static ChildFailure NoFamily { get; } = Of(ChildFailureKind.NoFamily);

    public static ChildFailure NotFound { get; } = Of(ChildFailureKind.NotFound);

    public static ChildFailure Invalid(ChildValidation validation) =>
        new(ChildFailureKind.Validation, validation.Errors, validation.Codes);

    private static ChildFailure Of(ChildFailureKind kind) =>
        new(kind, new Dictionary<string, string[]>(), new Dictionary<string, string>());
}
