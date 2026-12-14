namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>Body of <c>PUT /assignments/{id}/missions/{key}/reflection</c>. Empty text clears the reflection.</summary>
/// <param name="Text">Up to 280 characters; no digits, email addresses or links.</param>
public sealed record ReflectionRequest(string? Text);
