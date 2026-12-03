using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The list of <c>GET /1.3/zone</c>.
/// </summary>
/// <param name="Zone">The zones.</param>
internal sealed record UpCloudZoneListWire(
    [property: JsonPropertyName("zone")] IReadOnlyList<UpCloudZoneWire>? Zone);
