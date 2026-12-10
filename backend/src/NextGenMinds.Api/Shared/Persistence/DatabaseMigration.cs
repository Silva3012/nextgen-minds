using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Shared.Persistence;

public static class DatabaseMigration
{
    /// <summary>Applies pending migrations when <c>Database:MigrateOnStartup</c> is true.</summary>
    public static async Task MigrateDatabaseIfEnabledAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        if (!app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup)
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
