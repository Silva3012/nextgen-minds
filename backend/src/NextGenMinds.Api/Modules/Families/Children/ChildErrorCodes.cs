namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>Values of the <c>code</c> extension on ProblemDetails responses, and the values of the <c>fieldCodes</c> extension on a 400 (D-022).</summary>
public static class ChildErrorCodes
{
    public const string NameTaken = "child_name_taken";
    public const string LimitReached = "child_limit_reached";
    public const string ChildNotFound = "child_not_found";
    public const string PinTooEasy = "pin_too_easy";
}
