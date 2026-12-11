namespace NextGenMinds.Api.Modules.Families.KidMode;

/// <summary>Why an adult-only request is (or is not) blocked, in the order the checks run.</summary>
public enum KidModeStatus
{
    Off,
    KidModeOn,
    ChildSessionActive,
}
