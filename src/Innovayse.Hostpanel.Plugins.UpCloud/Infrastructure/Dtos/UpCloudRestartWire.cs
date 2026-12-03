using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// How to restart a server.
/// </summary>
/// <param name="StopType"><c>soft</c>.</param>
/// <param name="Timeout">The seconds of the soft stop, as text.</param>
/// <param name="TimeoutAction"><c>destroy</c>: cut the power when the soft stop runs out, so the restart always happens.</param>
internal sealed record UpCloudRestartWire(
    [property: JsonPropertyName("stop_type")] string StopType,
    [property: JsonPropertyName("timeout")] string Timeout,
    [property: JsonPropertyName("timeout_action")] string TimeoutAction);
