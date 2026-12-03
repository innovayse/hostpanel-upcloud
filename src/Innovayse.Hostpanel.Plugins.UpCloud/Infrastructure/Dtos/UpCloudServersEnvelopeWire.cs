using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>GET /1.3/server</c>.
/// </summary>
/// <param name="Servers">The list.</param>
internal sealed record UpCloudServersEnvelopeWire(
    [property: JsonPropertyName("servers")] UpCloudServerListWire? Servers);
