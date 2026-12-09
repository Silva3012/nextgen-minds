using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Shared.Ai.Anthropic;

/// <summary>
/// The one place that talks to the Anthropic Messages API: sends a request with JSON-schema structured output,
/// times it, prices it, and turns every provider problem into a failed <see cref="Result{TValue, TError}"/>.
/// Callers (generator, safety reviewer) only decide the prompt and what to do with the JSON.
/// </summary>
public sealed class AnthropicStructuredCaller
{
    private readonly AnthropicOptions _options;
    private readonly TimeProvider _time;
    private readonly Lazy<AnthropicClient> _client;

    public AnthropicStructuredCaller(IOptions<AnthropicOptions> options, TimeProvider time)
    {
        _options = options.Value;
        _time = time;
        // Built on first use, so an app with no key still starts (tests, CI).
        _client = new Lazy<AnthropicClient>(() => new AnthropicClient
        {
            ApiKey = _options.ApiKey,
            Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds),
        });
    }

    public async Task<Result<AiOutput<string>, AiFailure>> CallAsync(
        string purpose,
        string promptVersion,
        string system,
        IReadOnlyList<MessageParam> messages,
        JsonObject schema,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return Fail(purpose, promptVersion, 0, 0, TimeSpan.Zero, AiCallOutcomes.NotConfigured, "No Anthropic API key is configured.");
        }

        var started = _time.GetTimestamp();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        try
        {
            var reply = await _client.Value.Messages.Create(BuildRequest(system, messages, schema), cancellationToken: timeout.Token);
            return ReadReply(purpose, promptVersion, reply, _time.GetElapsedTime(started));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Fail(purpose, promptVersion, 0, 0, _time.GetElapsedTime(started), AiCallOutcomes.Timeout, "The AI provider took too long to answer.");
        }
        catch (AnthropicApiException ex)
        {
            return Fail(
                purpose,
                promptVersion,
                0,
                0,
                _time.GetElapsedTime(started),
                AiCallOutcomes.ProviderError,
                $"The AI provider returned an error (HTTP {(int)ex.StatusCode}).");
        }
        catch (AnthropicException)
        {
            return Fail(purpose, promptVersion, 0, 0, _time.GetElapsedTime(started), AiCallOutcomes.ProviderError, "The AI provider could not be reached.");
        }
    }

    private MessageCreateParams BuildRequest(string system, IReadOnlyList<MessageParam> messages, JsonObject schema) => new()
    {
        Model = _options.Model,
        MaxTokens = _options.MaxTokens,
        System = system,
        Messages = [.. messages],
        OutputConfig = new OutputConfig
        {
            Effort = ParseEffort(_options.Effort),
            Format = new JsonOutputFormat
            {
                Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(schema.ToJsonString())
                    ?? throw new InvalidOperationException("The output schema is empty."),
            },
        },
    };

    private Result<AiOutput<string>, AiFailure> ReadReply(string purpose, string promptVersion, Message reply, TimeSpan latency)
    {
        var input = reply.Usage.InputTokens;
        var output = reply.Usage.OutputTokens;

        if (reply.StopReason == "refusal")
        {
            return Fail(purpose, promptVersion, input, output, latency, AiCallOutcomes.Refused, "The AI model refused to answer.");
        }

        if (reply.StopReason == "max_tokens")
        {
            return Fail(purpose, promptVersion, input, output, latency, AiCallOutcomes.Truncated, "The AI answer was cut off at the token limit.");
        }

        var text = reply.Content.Select(block => block.Value).OfType<TextBlock>().LastOrDefault()?.Text;
        if (reply.StopReason != "end_turn" || string.IsNullOrWhiteSpace(text))
        {
            return Fail(purpose, promptVersion, input, output, latency, AiCallOutcomes.Unreadable, "The AI answer had no usable text.");
        }

        return Result<AiOutput<string>, AiFailure>.Success(
            new AiOutput<string>(text, Record(purpose, promptVersion, input, output, latency, AiCallOutcomes.Succeeded)));
    }

    private Result<AiOutput<string>, AiFailure> Fail(
        string purpose,
        string promptVersion,
        long input,
        long output,
        TimeSpan latency,
        string outcome,
        string reason) =>
        Result<AiOutput<string>, AiFailure>.Failure(
            new AiFailure(reason, Record(purpose, promptVersion, input, output, latency, outcome)));

    private AiCallRecord Record(string purpose, string promptVersion, long input, long output, TimeSpan latency, string outcome)
    {
        var cost = ((input * _options.InputPricePerMillionTokensUsd) + (output * _options.OutputPricePerMillionTokensUsd)) / 1_000_000m;
        return new AiCallRecord(purpose, promptVersion, _options.Model, input, output, cost, latency, outcome);
    }

    private static Effort ParseEffort(string value) => value switch
    {
        "low" => Effort.Low,
        "high" => Effort.High,
        "max" => Effort.Max,
        _ => Effort.Medium,
    };
}
