namespace NextGenMinds.Evals;

/// <summary>Summarises a ratings CSV. Makes no AI calls. Exit codes: 0 the bar was met, 1 it was not, 2 the file could not be read.</summary>
internal sealed class RatingsCommand(TextWriter output, TextWriter error)
{
    public async Task<int> ExecuteAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            await error.WriteLineAsync($"Could not find the ratings file: {path}");
            return 2;
        }

        var summary = RatingsSummariser.Summarise(await File.ReadAllTextAsync(path, cancellationToken));
        if (summary.IsFailure)
        {
            foreach (var problem in summary.Error)
            {
                await error.WriteLineAsync(problem);
            }

            return 2;
        }

        await output.WriteAsync(RatingsMarkdown.Render(summary.Value));
        return summary.Value.Verdict == Verdicts.Pass ? ExitCodes.BarMet : ExitCodes.BarNotMet;
    }
}
