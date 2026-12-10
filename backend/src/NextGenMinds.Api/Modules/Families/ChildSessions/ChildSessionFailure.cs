namespace NextGenMinds.Api.Modules.Families.ChildSessions;

/// <summary>Why a child could not log in. <see cref="AttemptsLeft"/> is set for a wrong PIN, <see cref="LockedUntil"/> for a lock.</summary>
public sealed record ChildSessionFailure(
    ChildSessionFailureKind Kind,
    int? AttemptsLeft = null,
    DateTimeOffset? LockedUntil = null)
{
    public static ChildSessionFailure NotSignedIn { get; } = new(ChildSessionFailureKind.NotSignedIn);

    public static ChildSessionFailure ChildNotFound { get; } = new(ChildSessionFailureKind.ChildNotFound);

    public static ChildSessionFailure WrongPin(int attemptsLeft) =>
        new(ChildSessionFailureKind.WrongPin, AttemptsLeft: attemptsLeft);

    public static ChildSessionFailure Locked(DateTimeOffset until) =>
        new(ChildSessionFailureKind.Locked, LockedUntil: until);
}
