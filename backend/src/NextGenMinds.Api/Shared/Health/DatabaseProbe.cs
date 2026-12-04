using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Shared.Health;

public sealed class DatabaseProbe(AppDbContext db) : IDatabaseProbe
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(3);

    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        try
        {
            return await db.Database.CanConnectAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
