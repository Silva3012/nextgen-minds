using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic.Models.Messages;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Shared.Ai.Anthropic;

/// <summary>
/// A second, separate model call that reads a Quest and returns <c>{ "safe": bool, "concerns": [string] }</c>
/// using <c>prompts/safety-review/v2.md</c>.
/// </summary>
public sealed class AnthropicSafetyReviewer(AnthropicStructuredCaller caller, PromptLoader prompts) : ISafetyReviewer
{
    private const string PromptName = "safety-review";
    private const string PromptVersion = "v2";

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private static readonly JsonObject _schema = new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["safe"] = new JsonObject { ["type"] = "boolean" },
            ["concerns"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } },
        },
        ["required"] = new JsonArray("safe", "concerns"),
        ["additionalProperties"] = false,
    };

    private readonly Lazy<PromptTemplate> _prompt = new(() => prompts.Load(PromptName, PromptVersion));

    public async Task<Result<AiOutput<SafetyVerdict>, AiFailure>> ReviewAsync(
        string questJson,
        IReadOnlyDictionary<string, string> ruleValues,
        CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>(ruleValues, StringComparer.Ordinal) { ["quest"] = questJson };
        var messages = new List<MessageParam> { new UserMessageParam { Content = _prompt.Value.Render("request", values) } };

        var reply = await caller.CallAsync(
            AiPurposes.SafetyReview,
            PromptVersion,
            _prompt.Value.Render("system", values),
            messages,
            _schema,
            cancellationToken);
        if (reply.IsFailure)
        {
            return Result<AiOutput<SafetyVerdict>, AiFailure>.Failure(reply.Error);
        }

        try
        {
            var verdict = JsonSerializer.Deserialize<SafetyVerdict>(reply.Value.Value, _json);
            if (verdict is not null)
            {
                return Result<AiOutput<SafetyVerdict>, AiFailure>.Success(new AiOutput<SafetyVerdict>(verdict, reply.Value.Call));
            }
        }
        catch (JsonException)
        {
            // Falls through: an unreadable verdict is a failed review, never a pass.
        }

        return Result<AiOutput<SafetyVerdict>, AiFailure>.Failure(new AiFailure(
            "The safety review answer could not be read.",
            reply.Value.Call with { Outcome = AiCallOutcomes.Unreadable }));
    }
}
