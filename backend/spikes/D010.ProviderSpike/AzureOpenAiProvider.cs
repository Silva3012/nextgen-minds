using System.Text.Json.Nodes;

namespace D010.ProviderSpike;

/// <summary>Azure OpenAI (Foundry) v1 Chat Completions with strict json_schema response_format.</summary>
internal sealed class AzureOpenAiProvider(HttpClient http, ProviderConfig config, Uri endpoint, string apiKey, JsonObject schema) : IChatProvider
{
    public async Task<ProviderReply> CompleteAsync(string system, IReadOnlyList<ChatTurn> turns, CancellationToken cancellationToken)
    {
        var messages = new JsonArray { new JsonObject { ["role"] = "system", ["content"] = system } };
        foreach (var turn in turns)
        {
            messages.Add(new JsonObject { ["role"] = turn.Role, ["content"] = turn.Content });
        }

        var body = new JsonObject
        {
            ["model"] = config.Model, // the deployment name
            ["messages"] = messages,
            ["max_completion_tokens"] = 16000,
            ["reasoning_effort"] = config.Effort,
            ["response_format"] = new JsonObject
            {
                ["type"] = "json_schema",
                ["json_schema"] = new JsonObject { ["name"] = "quest", ["strict"] = true, ["schema"] = schema.DeepClone() },
            },
        };
        var url = new Uri(endpoint, "openai/v1/chat/completions");
        var headers = new Dictionary<string, string> { ["api-key"] = apiKey };

        var (json, error, latency) = await HttpJson.PostAsync(http, url, headers, body, cancellationToken);
        if (json is null)
        {
            return new ProviderReply(null, 0, 0, latency, "error", error);
        }

        var choice = json["choices"]?[0];
        var stop = choice?["finish_reason"]?.GetValue<string>() ?? "unknown";
        var input = json["usage"]?["prompt_tokens"]?.GetValue<int>() ?? 0;
        var output = json["usage"]?["completion_tokens"]?.GetValue<int>() ?? 0;
        var refusal = choice?["message"]?["refusal"]?.GetValue<string>();
        var text = choice?["message"]?["content"]?.GetValue<string>();
        return stop == "stop" && text is not null && refusal is null
            ? new ProviderReply(text, input, output, latency, stop, null)
            : new ProviderReply(text, input, output, latency, stop, refusal is null ? $"finish_reason {stop}" : $"refusal: {refusal}");
    }
}
