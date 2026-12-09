namespace NextGenMinds.Api.Shared.Ai;

/// <summary>A draft the checks rejected, sent back to the generator with the reasons.</summary>
/// <param name="Json">The rejected Quest JSON.</param>
/// <param name="Problems">One plain-English line per problem found.</param>
public sealed record RejectedDraft(string Json, IReadOnlyList<string> Problems);
