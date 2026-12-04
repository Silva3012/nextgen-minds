using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Shared.Health;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HealthState
{
    Healthy,
    Unhealthy,
}
