namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

public sealed record EvidenceFailure(
    EvidenceFailureKind Kind,
    IReadOnlyDictionary<string, string[]> FieldErrors,
    IReadOnlyDictionary<string, string> FieldCodes)
{
    public static EvidenceFailure NoChild { get; } = Of(EvidenceFailureKind.NoChild);

    public static EvidenceFailure EvidenceNotFound { get; } = Of(EvidenceFailureKind.EvidenceNotFound);

    public static EvidenceFailure MissionNotFound { get; } = Of(EvidenceFailureKind.MissionNotFound);

    public static EvidenceFailure MissionNotOpen { get; } = Of(EvidenceFailureKind.MissionNotOpen);

    public static EvidenceFailure LimitReached { get; } = Of(EvidenceFailureKind.LimitReached);

    public static EvidenceFailure UploadInvalid { get; } = Of(EvidenceFailureKind.UploadInvalid);

    public static EvidenceFailure EvidenceRequired { get; } = Of(EvidenceFailureKind.EvidenceRequired);

    public static EvidenceFailure Invalid(IReadOnlyDictionary<string, string[]> errors, IReadOnlyDictionary<string, string> codes) =>
        new(EvidenceFailureKind.Validation, errors, codes);

    private static EvidenceFailure Of(EvidenceFailureKind kind) =>
        new(kind, new Dictionary<string, string[]>(), new Dictionary<string, string>());
}
