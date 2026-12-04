namespace NextGenMinds.Api.Shared.Health;

public interface IDatabaseProbe
{
    /// <summary>Returns true when the database answers within the probe timeout. Never throws for an unreachable database.</summary>
    Task<bool> IsReachableAsync(CancellationToken cancellationToken);
}
