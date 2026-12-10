namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>Values of the <c>code</c> extension on ProblemDetails responses, and the code a PIN error message starts with.</summary>
public static class ChildErrorCodes
{
    public const string NameTaken = "child_name_taken";
    public const string LimitReached = "child_limit_reached";
    public const string PinTooEasy = "pin_too_easy";
}
