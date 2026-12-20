using Npgsql;

namespace NextGenMinds.Evals;

/// <summary>
/// Writes the pilot families' ratings to a CSV for the eval set. Makes no AI calls. Exit codes: 0 written, 2 could not read the
/// database or write the file. It never prints the connection string.
/// </summary>
internal sealed class ExportRatingsCommand(IPilotRatingSource source, TextWriter output, TextWriter error)
{
    public async Task<int> ExecuteAsync(string outPath, CancellationToken cancellationToken)
    {
        IReadOnlyList<PilotRating> ratings;
        try
        {
            ratings = await source.ReadAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException or ArgumentException)
        {
            // Npgsql's messages say what failed (host unreachable, firewall, bad login) and never repeat the password.
            await error.WriteLineAsync($"Could not read the ratings: {exception.Message}");
            return ExitCodes.CouldNotRun;
        }

        var (csv, withheld) = PilotRatingsCsv.Render(ratings);
        try
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(outPath));
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            await File.WriteAllTextAsync(outPath, csv, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await error.WriteLineAsync($"Could not write {outPath}: {exception.Message}");
            return ExitCodes.CouldNotRun;
        }

        await output.WriteLineAsync($"Wrote {ratings.Count} rating(s) to {outPath}.");
        if (withheld > 0)
        {
            await output.WriteLineAsync($"{withheld} comment(s) looked like contact details and were withheld.");
        }

        return ExitCodes.BarMet;
    }
}
