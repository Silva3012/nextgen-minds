namespace NextGenMinds.Api.Shared.Ai;

/// <summary>The values of the <c>Ai:Provider</c> setting.</summary>
public static class AiProviderNames
{
    public const string ConfigKey = "Ai:Provider";

    /// <summary>The real provider (D-010). The default.</summary>
    public const string Anthropic = "Anthropic";

    /// <summary>A stand-in that returns one known-good Quest. Development only.</summary>
    public const string Fake = "Fake";
}
