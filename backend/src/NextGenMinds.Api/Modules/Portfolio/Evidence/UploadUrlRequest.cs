namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>Body of <c>POST /evidence/upload-url</c>.</summary>
/// <param name="AssignmentId">The child's assignment.</param>
/// <param name="MissionKey">The mission's key from the assignment view.</param>
/// <param name="Kind"><c>Photo</c> or <c>Audio</c>.</param>
/// <param name="ContentType">Photo: <c>image/jpeg</c>. Audio: <c>audio/webm</c>, <c>audio/mp4</c> or <c>audio/ogg</c> (codec parameters are ignored).</param>
/// <param name="SizeBytes">The file's size. Photo up to 2 MB, audio up to 3 MB.</param>
public sealed record UploadUrlRequest(Guid AssignmentId, string? MissionKey, string? Kind, string? ContentType, long SizeBytes);
