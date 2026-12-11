namespace NextGenMinds.Api.Modules.Families.ChildSessions;

/// <summary>Values of the <c>code</c> extension on child-session ProblemDetails responses.</summary>
public static class ChildSessionErrorCodes
{
    public const string WrongPin = "wrong_pin";
    public const string PinLocked = "pin_locked";
    public const string ChildNotFound = "child_not_found";
    public const string ChildSessionActive = "child_session_active";
    public const string KidModeOn = "kid_mode_on";
}
