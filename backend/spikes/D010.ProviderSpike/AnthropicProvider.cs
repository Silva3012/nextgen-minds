using System.Text.Json.Nodes;

namespace D010.ProviderSpike;

/// <summary>Claude Messages API with JSON-schema structured output (output_config.format).</summary>
internal sealed class AnthropicProvider(HttpClient http, ProviderConfig config, string apiKey, JsonObject schema) : IChatProvider
{
    private static readonly Uri _url = new("https://api.anthropic.com/v1/messages");

    public async Task<ProviderReply> CompleteAsync(string system, IReadOnlyList<ChatTurn> turns, CancellationToken cancellationToken)
    {
        var messages = new JsonArray();
        foreach (var turn in turns)
        {
            messages.Add(new JsonObject { ["role"] = turn.Role, ["content"] = turn.Content });
        }

        var body = new JsonObject
        {
            ["model"] = config.Model,
            ["max_tokens"] = 16000,
            ["system"] = system,
            ["messages"] = messages,
            ["output_config"] = new JsonObject
            {
                ["effort"] = config.Effort,
                ["format"] = new JsonObject { ["type"] = "json_schema", ["schema"] = schema.DeepClone() },
            },
        };
        var headers = new Dictionary<string, string> { ["x-api-key"] = apiKey, ["anthropic-version"] = "2023-06-01" };

        var (json, error, latency) = await HttpJson.PostAsync(http, _url, headers, body, cancellationToken);
        if (json is null)
        {
            return new ProviderReply(null, 0, 0, latency, "error", error);
        }

        var stop = json["stop_reason"]?.GetValue<string>() ?? "unknown";
        var input = json["usage"]?["input_tokens"]?.GetValue<int>() ?? 0;
        var output = json["usage"]?["output_tokens"]?.GetValue<int>() ?? 0;
        var text = json["content"]?.AsArray()
            .Where(b => b?["type"]?.GetValue<string>() == "text")
            .Select(b => b!["text"]!.GetValue<string>()) // ! safe: filtered to text blocks, which always carry text.
            .LastOrDefault();
        return stop == "end_turn" && text is not null
            ? new ProviderReply(text, input, output, latency, stop, null)
            : new ProviderReply(text, input, output, latency, stop, $"stop_reason {stop}");
    }
}
