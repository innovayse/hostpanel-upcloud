using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The list of <c>GET /1.3/server</c>.
/// </summary>
/// <param name="Server">The servers of the page.</param>
internal sealed record UpCloudServerListWire(
    [property: JsonPropertyName("server")] IReadOnlyList<UpCloudServerWire>? Server);
