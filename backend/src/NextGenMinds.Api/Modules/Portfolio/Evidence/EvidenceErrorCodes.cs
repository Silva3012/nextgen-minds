namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// Values of the <c>fieldCodes</c> extension on a 400 (D-022) and of the <c>code</c> extension on a 400, 404 or 409.
/// A client may recognise these; it never parses the messages.
/// </summary>
public static class EvidenceErrorCodes
{
    public const string KindInvalid = "kind_invalid";
    public const string ContentTypeNotAllowed = "content_type_not_allowed";
    public const string SizeRequired = "size_required";
    public const string SizeTooLarge = "size_too_large";
    public const string ReflectionTooLong = "reflection_too_long";
    public const string ReflectionNotAllowed = "reflection_not_allowed";
    public const string ReflectionPersonalDetails = "reflection_personal_details";

    public const string EvidenceNotFound = "evidence_not_found";
    public const string MissionNotFound = "mission_not_found";
    public const string MissionNotOpen = "mission_not_open";
    public const string EvidenceLimit = "evidence_limit";
    public const string EvidenceRequired = "evidence_required";
    public const string UploadInvalid = "upload_invalid";
}
