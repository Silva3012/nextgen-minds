namespace NextGenMinds.IntegrationTests.Families;

/// <summary>A clock tests can move forward. Starts at the real current time.</summary>
internal sealed class MutableTimeProvider : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
