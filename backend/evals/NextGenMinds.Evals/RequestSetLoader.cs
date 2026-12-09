using System.Text.Json;
using System.Text.RegularExpressions;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Evals;

/// <summary>Reads and checks the fixed request set, and picks the subset a run should use.</summary>
internal static partial class RequestSetLoader
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public static Result<IReadOnlyList<EvalRequest>, string> Load(string json)
    {
        List<EvalRequest>? requests;
        try
        {
            requests = JsonSerializer.Deserialize<List<EvalRequest>>(json, _json);
        }
        catch (JsonException exception)
        {
            return Fail($"requests.json is not valid: {exception.Message}");
        }

        if (requests is null || requests.Count == 0)
        {
            return Fail("requests.json has no requests.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var request in requests)
        {
            var problem = Check(request);
            if (problem is not null)
            {
                return Fail($"Request '{request?.Id}': {problem}");
            }

            if (!seen.Add(request!.Id))
            {
                return Fail($"Request id '{request.Id}' is used twice.");
            }
        }

        return Result<IReadOnlyList<EvalRequest>, string>.Success(requests);
    }

    /// <summary>Keeps the requests named in <paramref name="onlyIds"/> (all when empty), then the first <paramref name="limit"/>.</summary>
    public static Result<IReadOnlyList<EvalRequest>, string> Select(
        IReadOnlyList<EvalRequest> all,
        IReadOnlyList<string> onlyIds,
        int? limit)
    {
        IEnumerable<EvalRequest> selected = all;
        if (onlyIds.Count > 0)
        {
            var unknown = onlyIds.Where(id => all.All(request => request.Id != id)).ToList();
            if (unknown.Count > 0)
            {
                return Fail($"No request with id: {string.Join(", ", unknown)}.");
            }

            selected = all.Where(request => onlyIds.Contains(request.Id));
        }

        if (limit is { } count)
        {
            selected = selected.Take(count);
        }

        return Result<IReadOnlyList<EvalRequest>, string>.Success(selected.ToList());
    }

    private static string? Check(EvalRequest? request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Id) || !IdPattern().IsMatch(request.Id))
        {
            return "needs an id of lower-case letters, digits and dashes.";
        }

        if (string.IsNullOrWhiteSpace(request.Why))
        {
            return "needs a one-line 'why'.";
        }

        if (request.Interests is null || request.Interests.Count == 0 || request.Interests.Any(string.IsNullOrWhiteSpace))
        {
            return "needs at least one interest, none of them blank.";
        }

        return request.Sessions > 0 && request.MinutesPerSession > 0 ? null : "needs sessions and minutesPerSession above 0.";
    }

    private static Result<IReadOnlyList<EvalRequest>, string> Fail(string message) =>
        Result<IReadOnlyList<EvalRequest>, string>.Failure(message);

    [GeneratedRegex("^[a-z0-9][a-z0-9-]*$")]
    private static partial Regex IdPattern();
}
