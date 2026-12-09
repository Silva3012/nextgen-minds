namespace NextGenMinds.Api.Shared.Ai;

/// <summary>What a successful model call returns: the value and the record of the call that made it.</summary>
public sealed record AiOutput<TValue>(TValue Value, AiCallRecord Call);
