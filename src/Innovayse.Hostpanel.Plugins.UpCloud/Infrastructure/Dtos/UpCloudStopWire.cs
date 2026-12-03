using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// How to stop a server.
/// </summary>
/// <param name="StopType"><c>soft</c> or <c>hard</c>.</param>
/// <param name="Timeout">The seconds of a soft stop, as text, 1 to 600.</param>
internal sealed record UpCloudStopWire(
    [property: JsonPropertyName("stop_type")] string StopType,
    [property: JsonPropertyName("timeout")] string Timeout);
