using System.Globalization;
using Anthropic.Models.Messages;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Shared.Ai.Anthropic;

/// <summary>Asks Claude for a Quest draft using <c>prompts/quest-generator/v1.md</c> and the Quest JSON Schema.</summary>
public sealed class AnthropicQuestGenerator(AnthropicStructuredCaller caller, PromptLoader prompts) : IQuestGenerator
{
    private const string PromptName = "quest-generator";
    private const string PromptVersion = "v1";

    private readonly Lazy<PromptTemplate> _prompt = new(() => prompts.Load(PromptName, PromptVersion));

    public Task<Result<AiOutput<string>, AiFailure>> GenerateAsync(QuestDraftRequest request, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>(request.RuleValues, StringComparer.Ordinal)
        {
            ["language"] = request.Language,
            ["ageBand"] = request.AgeBand,
            ["interests"] = string.Join("; ", request.Interests),
            ["sessions"] = request.Sessions.ToString(CultureInfo.InvariantCulture),
            ["minutesPerSession"] = request.MinutesPerSession.ToString(CultureInfo.InvariantCulture),
        };

        var messages = new List<MessageParam> { new UserMessageParam { Content = _prompt.Value.Render("request", values) } };
        if (request.Rejected is { } rejected)
        {
            values["problems"] = string.Join('\n', rejected.Problems.Select(problem => "- " + problem));
            messages.Add(new AssistantMessageParam { Content = rejected.Json });
            messages.Add(new UserMessageParam { Content = _prompt.Value.Render("retry", values) });
        }

        return caller.CallAsync(
            AiPurposes.QuestGeneration,
            PromptVersion,
            _prompt.Value.Render("system", values),
            messages,
            QuestOutputSchema.Create(request.Language),
            cancellationToken);
    }
}
