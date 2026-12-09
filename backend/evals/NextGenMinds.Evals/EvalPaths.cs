namespace NextGenMinds.Evals;

/// <summary>Finds <c>backend/evals</c> from wherever the command was started, so the defaults work from any folder in the repo.</summary>
internal static class EvalPaths
{
    public static string FindEvalsRoot(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "backend", "evals");
            if (Directory.Exists(Path.Combine(candidate, "quest-set")))
            {
                return candidate;
            }
        }

        return Path.Combine(startDirectory, "backend", "evals");
    }
}
