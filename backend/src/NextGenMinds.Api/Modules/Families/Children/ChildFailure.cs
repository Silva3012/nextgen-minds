namespace NextGenMinds.Api.Modules.Families.Children;

public sealed record ChildFailure(ChildFailureKind Kind, IReadOnlyDictionary<string, string[]> FieldErrors)
{
    public static ChildFailure Invalid(IReadOnlyDictionary<string, string[]> fieldErrors) =>
        new(ChildFailureKind.Validation, fieldErrors);

    public static ChildFailure NameTaken { get; } = Of(ChildFailureKind.NameTaken);

    public static ChildFailure LimitReached { get; } = Of(ChildFailureKind.LimitReached);

    public static ChildFailure NoFamily { get; } = Of(ChildFailureKind.NoFamily);

    private static ChildFailure Of(ChildFailureKind kind) => new(kind, new Dictionary<string, string[]>());
}
