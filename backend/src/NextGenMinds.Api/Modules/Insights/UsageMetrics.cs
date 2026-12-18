using System.Diagnostics.Metrics;
using NextGenMinds.Api.Modules.Insights.Model;

namespace NextGenMinds.Api.Modules.Insights;

/// <summary>
/// The counters behind the usage events, on one <see cref="Meter"/>. Exported to Application Insights when it is
/// configured (the meter is added by <c>AddMeter(UsageMetrics.MeterName)</c>); without it they are only counted in process. Tags are the kind only:
/// never a family or a child, so the series stay few.
/// </summary>
public sealed class UsageMetrics : IDisposable
{
    public const string MeterName = "NextGenMinds.Usage";

    private readonly Meter _meter;
    private readonly Counter<long> _events;
    private readonly Histogram<double> _questCost;

    public UsageMetrics(IMeterFactory meterFactory)
    {
        _meter = meterFactory.Create(MeterName);
        _events = _meter.CreateCounter<long>("nextgenminds.usage.events", description: "Usage events by kind");
        _questCost = _meter.CreateHistogram<double>("nextgenminds.quest.cost", unit: "USD", description: "AI cost of making one Quest, retries and safety review included");
    }

    public void CountEvent(UsageEventKind kind) =>
        _events.Add(1, new KeyValuePair<string, object?>("kind", kind.ToString()));

    public void RecordQuestCost(decimal costUsd) => _questCost.Record((double)costUsd);

    public void Dispose() => _meter.Dispose();
}
