namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>Answer of <c>POST /evidence/upload-url</c>. The browser PUTs the file to <see cref="UploadUrl"/> with exactly these headers, then confirms.</summary>
/// <param name="EvidenceId">Id to confirm or delete.</param>
/// <param name="UploadUrl">Signed storage link, valid until <paramref name="ExpiresAt"/>. A secret: never log or store it.</param>
/// <param name="ExpiresAt">When the link stops working (five minutes).</param>
/// <param name="Headers">Request headers to send with the PUT: <c>x-ms-blob-type</c> and <c>Content-Type</c>.</param>
public sealed record UploadUrlResponse(
    Guid EvidenceId,
    string UploadUrl,
    DateTimeOffset ExpiresAt,
    IReadOnlyDictionary<string, string> Headers);
