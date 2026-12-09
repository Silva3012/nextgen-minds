namespace NextGenMinds.Evals;

/// <summary>What the summary needs to know about the run besides its results.</summary>
/// <param name="RequestsPlanned">Requests selected for this run.</param>
/// <param name="RequestsInSet">Requests in the whole set; null means the same as planned (a full run).</param>
internal sealed record RunInfo(string Model, DateTimeOffset StartedAtUtc, int RequestsPlanned, int? RequestsInSet = null)
{
    public int SetSize => RequestsInSet ?? RequestsPlanned;

    /// <summary>A run of fewer requests than the whole set is a smoke run, not M0 evidence.</summary>
    public bool IsSubset => RequestsPlanned < SetSize;
}
