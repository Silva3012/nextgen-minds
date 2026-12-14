namespace NextGenMinds.IntegrationTests.Families;

/// <summary>A clock tests can move forward. Starts at the real current time.</summary>
internal sealed class MutableTimeProvider : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;

    /// <summary>Moves the clock to a given time (also backwards, for example to issue an upload link that is already expired).</summary>
    public void SetTo(DateTimeOffset now) => _now = now;

    /// <summary>
    /// Catches up with the real clock, never going back. The frozen clock stands still while a test class runs, but the
    /// storage emulator checks upload links against real time, so a link must be signed from a time near the real one.
    /// </summary>
    public void CatchUpWithSystemClock() => _now = DateTimeOffset.UtcNow > _now ? DateTimeOffset.UtcNow : _now;
}
