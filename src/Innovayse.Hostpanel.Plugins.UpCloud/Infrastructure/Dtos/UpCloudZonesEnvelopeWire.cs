using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>GET /1.3/zone</c>.
/// </summary>
/// <param name="Zones">The list.</param>
internal sealed record UpCloudZonesEnvelopeWire(
    [property: JsonPropertyName("zones")] UpCloudZoneListWire? Zones);
