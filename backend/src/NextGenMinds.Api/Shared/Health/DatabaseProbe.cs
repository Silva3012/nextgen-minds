using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Persistence;
using Npgsql;

namespace NextGenMinds.Api.Shared.Health;

public sealed class DatabaseProbe(AppDbContext db) : IDatabaseProbe
{
    private const int _timeoutSeconds = 3;

    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken)
    {
        var connectionString = db.Database.GetConnectionString();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        // Npgsql's Timeout covers the whole open, including the startup handshake, which a cancellation
        // token alone does not interrupt. Use a dedicated connection with a short timeout and no pooling
        // so a hung attempt cannot hold a pooled connection.
        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Timeout = _timeoutSeconds,
            CommandTimeout = _timeoutSeconds,
            Pooling = false,
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

        try
        {
            await using var connection = new NpgsqlConnection(builder.ConnectionString);
            await connection.OpenAsync(timeout.Token);
            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (NpgsqlException)
        {
            return false;
        }
        catch (SocketException)
        {
            return false;
        }
        catch (TimeoutException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
