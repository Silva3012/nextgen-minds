namespace NextGenMinds.Evals;

/// <summary>Where the pilot's ratings come from: the production database in real use, a fake in tests.</summary>
internal interface IPilotRatingSource
{
    Task<IReadOnlyList<PilotRating>> ReadAsync(CancellationToken cancellationToken);
}
