using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /1.3/server/{uuid}/stop</c>.
/// </summary>
/// <param name="StopServer">The stop.</param>
internal sealed record UpCloudStopEnvelopeWire(
    [property: JsonPropertyName("stop_server")] UpCloudStopWire StopServer);
