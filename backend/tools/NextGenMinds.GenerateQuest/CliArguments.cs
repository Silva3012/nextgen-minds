using NextGenMinds.Api.Modules.Quests.Generation;

namespace NextGenMinds.GenerateQuest;

/// <summary>Reads <c>--interests "a,b" --sessions 6 --minutes 45</c> into a <see cref="QuestRequest"/>.</summary>
internal static class CliArguments
{
    public const string Usage =
        "Usage: dotnet run --project backend/tools/NextGenMinds.GenerateQuest -- --interests \"football,music\" --sessions 6 --minutes 45";

    public static (QuestRequest? Request, string? Error) Parse(IReadOnlyList<string> args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Count; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Count)
            {
                return (null, $"Could not read '{args[i]}'.");
            }

            values[args[i][2..]] = args[i + 1];
        }

        if (!values.TryGetValue("interests", out var interestText))
        {
            return (null, "--interests is required.");
        }

        var interests = interestText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (interests.Length == 0)
        {
            return (null, "--interests needs at least one interest.");
        }

        if (!TryPositive(values, "sessions", out var sessions) || !TryPositive(values, "minutes", out var minutes))
        {
            return (null, "--sessions and --minutes are required and must be whole numbers above 0.");
        }

        return (new QuestRequest(interests, sessions, minutes), null);
    }

    private static bool TryPositive(Dictionary<string, string> values, string key, out int number)
    {
        number = 0;
        return values.TryGetValue(key, out var text) && int.TryParse(text, out number) && number > 0;
    }
}
