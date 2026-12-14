namespace NextGenMinds.Api.Modules.Portfolio.Storage;

/// <summary>What storage says about a blob, not what the browser claimed.</summary>
public sealed record StoredBlob(long SizeBytes, string ContentType);
