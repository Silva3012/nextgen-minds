namespace NextGenMinds.Api.Modules.Portfolio.Storage;

/// <summary>A signed upload link. The link is a secret while valid: never log it.</summary>
public sealed record UploadGrant(Uri Url, DateTimeOffset ExpiresAt);
