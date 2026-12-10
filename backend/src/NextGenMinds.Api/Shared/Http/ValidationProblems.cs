namespace NextGenMinds.Api.Shared.Http;

/// <summary>Builds the 400 response: plain messages in <c>errors</c>, machine-readable codes in <c>fieldCodes</c> (D-022).</summary>
public static class ValidationProblems
{
    public static IResult Create(
        IReadOnlyDictionary<string, string[]> fieldErrors,
        IReadOnlyDictionary<string, string>? fieldCodes = null)
    {
        var extensions = fieldCodes is { Count: > 0 }
            ? new Dictionary<string, object?> { ["fieldCodes"] = fieldCodes }
            : null;
        return Results.ValidationProblem(
            fieldErrors.ToDictionary(pair => pair.Key, pair => pair.Value),
            extensions: extensions);
    }
}
