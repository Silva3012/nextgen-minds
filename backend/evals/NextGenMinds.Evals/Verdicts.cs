namespace NextGenMinds.Evals;

/// <summary>The words a report uses for how a run (or the ratings) went against the bar.</summary>
internal static class Verdicts
{
    public const string Pass = "PASS";
    public const string Fail = "FAIL";

    /// <summary>The run stopped (cost cap or Ctrl+C) before every request ran, so it says nothing about the bar.</summary>
    public const string Incomplete = "INCOMPLETE";
}
