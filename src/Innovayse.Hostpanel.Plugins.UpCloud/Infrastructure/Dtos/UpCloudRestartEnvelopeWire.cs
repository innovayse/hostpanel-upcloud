using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /1.3/server/{uuid}/restart</c>.
/// </summary>
/// <param name="RestartServer">The restart.</param>
internal sealed record UpCloudRestartEnvelopeWire(
    [property: JsonPropertyName("restart_server")] UpCloudRestartWire RestartServer);
