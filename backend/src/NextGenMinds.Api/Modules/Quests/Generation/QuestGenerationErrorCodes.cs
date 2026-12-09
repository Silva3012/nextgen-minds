namespace NextGenMinds.Api.Modules.Quests.Generation;

/// <summary>Stable codes for <see cref="QuestGenerationFailure.Code"/>. Never rename one: S2.x maps them to HTTP and UI.</summary>
public static class QuestGenerationErrorCodes
{
    /// <summary>Every attempt either failed the Quest validator or failed at the provider, and at least one draft was invalid.</summary>
    public const string InvalidAfterRetries = "generation.invalidAfterRetries";

    /// <summary>The safety review found concerns with a valid Quest.</summary>
    public const string Unsafe = "generation.unsafe";

    /// <summary>The provider gave no usable answer (timeout, error, refusal, no key), so there was nothing to check.</summary>
    public const string ProviderFailed = "generation.providerFailed";
}
