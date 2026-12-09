namespace NextGenMinds.Evals;

/// <summary>What the runner returns to the shell.</summary>
internal static class ExitCodes
{
    public const int BarMet = 0;
    public const int BarNotMet = 1;
    public const int CouldNotRun = 2;
    public const int Incomplete = 3;
}
