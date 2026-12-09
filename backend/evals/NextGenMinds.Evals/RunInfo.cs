namespace NextGenMinds.Evals;

/// <summary>What the summary needs to know about the run besides its results.</summary>
internal sealed record RunInfo(string Model, DateTimeOffset StartedAtUtc, int RequestsPlanned);
