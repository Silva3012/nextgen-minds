using NextGenMinds.Evals;

namespace NextGenMinds.UnitTests.Evals;

public sealed class ArgumentsAndRequestSetTests
{
    [Fact]
    public void Parse_NoArguments_UsesTheDefaults()
    {
        var result = EvalArguments.Parse([]);

        Assert.True(result.IsSuccess);
        Assert.Equal(0.50m, result.Value.MaxCostUsd);
        Assert.Null(result.Value.Limit);
        Assert.Empty(result.Value.OnlyIds);
        Assert.Null(result.Value.RatingsPath);
    }

    [Fact]
    public void Parse_AllOptions_AreRead()
    {
        var result = EvalArguments.Parse(["--only", "a, b", "--limit", "3", "--max-cost-usd", "0.25", "--ratings", "r.csv"]);

        Assert.True(result.IsSuccess);
        Assert.Equal(["a", "b"], result.Value.OnlyIds);
        Assert.Equal(3, result.Value.Limit);
        Assert.Equal(0.25m, result.Value.MaxCostUsd);
        Assert.Equal("r.csv", result.Value.RatingsPath);
    }

    [Theory]
    [InlineData("--limit", "0")]
    [InlineData("--limit", "x")]
    [InlineData("--max-cost-usd", "0")]
    [InlineData("--max-cost-usd", "-1")]
    [InlineData("--unknown", "1")]
    [InlineData("limit", "1")]
    public void Parse_BadOption_ReturnsAnError(string name, string value)
    {
        Assert.True(EvalArguments.Parse([name, value]).IsFailure);
    }

    [Fact]
    public void Parse_OptionWithoutValue_ReturnsAnError()
    {
        Assert.True(EvalArguments.Parse(["--limit"]).IsFailure);
    }

    [Fact]
    public void Load_TheCommittedRequestSet_IsValidAndCoversTheMix()
    {
        var path = Path.Combine(EvalPaths.FindEvalsRoot(AppContext.BaseDirectory), "quest-set", "requests.json");

        var result = RequestSetLoader.Load(File.ReadAllText(path));

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error : string.Empty);
        var requests = result.Value;
        Assert.InRange(requests.Count, 18, 24);
        Assert.Contains(requests, request => request.Interests.Count == 1);
        Assert.Contains(requests, request => request.Interests.Count > 1);
        Assert.All(requests, request => Assert.InRange(request.Sessions, 3, 8));
        Assert.All(requests, request => Assert.InRange(request.MinutesPerSession, 20, 60));
        Assert.Contains(requests, request => request.Sessions == 3);
        Assert.Contains(requests, request => request.Sessions == 8);
        Assert.Contains(requests, request => request.MinutesPerSession == 20);
        Assert.Contains(requests, request => request.MinutesPerSession == 60);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("""[{ "id": "A B", "why": "x", "interests": ["a"], "sessions": 3, "minutesPerSession": 30 }]""")]
    [InlineData("""[{ "id": "a", "why": "", "interests": ["a"], "sessions": 3, "minutesPerSession": 30 }]""")]
    [InlineData("""[{ "id": "a", "why": "x", "interests": [], "sessions": 3, "minutesPerSession": 30 }]""")]
    [InlineData("""[{ "id": "a", "why": "x", "interests": ["a"], "sessions": 0, "minutesPerSession": 30 }]""")]
    [InlineData("""[{ "id": "a", "why": "x", "interests": ["a"], "sessions": 3, "minutesPerSession": 30 },{ "id": "a", "why": "x", "interests": ["a"], "sessions": 3, "minutesPerSession": 30 }]""")]
    public void Load_BadSet_ReturnsAnError(string json)
    {
        Assert.True(RequestSetLoader.Load(json).IsFailure);
    }

    [Fact]
    public void Select_OnlyThenLimit_KeepsFileOrder()
    {
        var all = new[] { EvalData.Request("a"), EvalData.Request("b"), EvalData.Request("c") };

        var result = RequestSetLoader.Select(all, ["c", "a", "b"], 2);

        Assert.Equal(["a", "b"], result.Value.Select(request => request.Id).ToList());
    }

    [Fact]
    public void Select_UnknownId_ReturnsAnError()
    {
        Assert.True(RequestSetLoader.Select([EvalData.Request("a")], ["zzz"], null).IsFailure);
    }

    [Fact]
    public void PerRequestUsd_DefaultHaikuPrices_IsHalfACent()
    {
        Assert.Equal(0.005m, CostEstimator.PerRequestUsd(new NextGenMinds.Api.Shared.Ai.AnthropicOptions()));
    }

    [Fact]
    public void PerRequestUsd_DearerModel_ScalesUp()
    {
        var sonnet = new NextGenMinds.Api.Shared.Ai.AnthropicOptions { InputPricePerMillionTokensUsd = 0.30m, OutputPricePerMillionTokensUsd = 1.50m };

        Assert.Equal(0.015m, CostEstimator.PerRequestUsd(sonnet));
    }
}
