namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// A model call that did not give a usable answer (timeout, provider error, refusal, cut-off, no key).
/// The call is still recorded, so it can be logged like any other.
/// </summary>
/// <param name="Reason">Plain-English reason. Never holds prompt or Quest text.</param>
/// <param name="Call">The record of the failed call.</param>
public sealed record AiFailure(string Reason, AiCallRecord Call);
