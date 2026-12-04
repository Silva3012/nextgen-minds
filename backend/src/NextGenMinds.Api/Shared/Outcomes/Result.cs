namespace NextGenMinds.Api.Shared.Outcomes;

/// <summary>
/// Outcome of an operation that can fail in an expected way. Exceptions stay for the truly exceptional.
/// </summary>
/// <typeparam name="TValue">What a success carries.</typeparam>
/// <typeparam name="TError">What a failure carries (for example a list of validation errors).</typeparam>
public sealed class Result<TValue, TError>
{
    private readonly TValue? _value;
    private readonly TError? _error;

    private Result(TValue? value, TError? error, bool isSuccess)
    {
        _value = value;
        _error = error;
        IsSuccess = isSuccess;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public TError Error => IsFailure
        ? _error!
        : throw new InvalidOperationException("A successful result has no error.");

    // Factories on the generic type read best at call sites (Result<Quest, E>.Success(q)); the type is a closed pair.
#pragma warning disable CA1000
    public static Result<TValue, TError> Success(TValue value) => new(value, default, true);

    public static Result<TValue, TError> Failure(TError error) => new(default, error, false);
#pragma warning restore CA1000
}
