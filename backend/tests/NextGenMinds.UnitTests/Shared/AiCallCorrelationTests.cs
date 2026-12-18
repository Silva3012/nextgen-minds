using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.UnitTests.Shared;

public sealed class AiCallCorrelationTests
{
    [Fact]
    public void CurrentQuestRequestId_OutsideAScope_IsNull()
    {
        Assert.Null(AiCallCorrelation.CurrentQuestRequestId);
    }

    [Fact]
    public async Task CurrentQuestRequestId_InsideAScope_FlowsThroughAwaitsAndIsRestoredAfterwards()
    {
        var id = Guid.NewGuid();
        Guid? seen;

        using (AiCallCorrelation.ForQuestRequest(id))
        {
            await Task.Delay(5);
            seen = await Task.Run(() => AiCallCorrelation.CurrentQuestRequestId);
        }

        Assert.Equal(id, seen);
        Assert.Null(AiCallCorrelation.CurrentQuestRequestId);
    }

    [Fact]
    public void ForQuestRequest_Nested_RestoresTheOuterId()
    {
        var outer = Guid.NewGuid();
        using var outerScope = AiCallCorrelation.ForQuestRequest(outer);

        using (AiCallCorrelation.ForQuestRequest(Guid.NewGuid()))
        {
        }

        Assert.Equal(outer, AiCallCorrelation.CurrentQuestRequestId);
    }
}
