using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Evals;

/// <summary>What <c>export-ratings</c> was asked to do.</summary>
/// <param name="Connection">The Npgsql connection string of the database to read.</param>
/// <param name="OutPath">The CSV file to write, or null for the default next to <c>ratings.csv</c>.</param>
internal sealed record ExportRatingsArguments(string Connection, string? OutPath)
{
    public const string CommandName = "export-ratings";

    /// <summary>The environment variable that can carry the connection string instead of <c>--connection</c> (keeps the password out of shell history).</summary>
    public const string ConnectionVariable = "NGM_EXPORT_CONNECTION";

    public const string Usage =
        "Usage: dotnet run --project backend/evals/NextGenMinds.Evals -- export-ratings --connection <connection string> [--out <file.csv>]"
        + $" (or set {ConnectionVariable} instead of --connection)";

    /// <param name="args">The arguments after <c>export-ratings</c>.</param>
    /// <param name="connectionFromEnvironment">The value of <see cref="ConnectionVariable"/>, if set.</param>
    public static Result<ExportRatingsArguments, string> Parse(IReadOnlyList<string> args, string? connectionFromEnvironment)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Count; i += 2)
        {
            if (args[i] is not ("--connection" or "--out"))
            {
                return Fail($"Could not read '{args[i]}'.");
            }

            if (i + 1 >= args.Count)
            {
                return Fail($"{args[i]} needs a value.");
            }

            values[args[i][2..]] = args[i + 1];
        }

        var connection = values.GetValueOrDefault("connection") ?? connectionFromEnvironment;
        return string.IsNullOrWhiteSpace(connection)
            ? Fail("A connection string is needed.")
            : Result<ExportRatingsArguments, string>.Success(new ExportRatingsArguments(connection, values.GetValueOrDefault("out")));
    }

    private static Result<ExportRatingsArguments, string> Fail(string message) =>
        Result<ExportRatingsArguments, string>.Failure(message);
}
