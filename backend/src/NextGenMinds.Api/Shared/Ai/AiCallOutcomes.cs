namespace NextGenMinds.Api.Shared.Ai;

/// <summary>Stable outcome words for <see cref="AiCallRecord.Outcome"/>.</summary>
public static class AiCallOutcomes
{
    /// <summary>The provider answered and the answer was used.</summary>
    public const string Succeeded = "succeeded";

    /// <summary>The provider answered, but the Quest failed the validator.</summary>
    public const string Rejected = "rejected";

    /// <summary>The provider answered, but the safety review found concerns.</summary>
    public const string Unsafe = "unsafe";

    /// <summary>The call took longer than the configured timeout.</summary>
    public const string Timeout = "timeout";

    /// <summary>The provider or the network returned an error.</summary>
    public const string ProviderError = "providerError";

    /// <summary>The model refused to answer.</summary>
    public const string Refused = "refused";

    /// <summary>The answer was cut off at the token limit.</summary>
    public const string Truncated = "truncated";

    /// <summary>The provider answered with no usable text, or text that could not be read.</summary>
    public const string Unreadable = "unreadable";

    /// <summary>No API key is configured, so no call was made.</summary>
    public const string NotConfigured = "notConfigured";
}
