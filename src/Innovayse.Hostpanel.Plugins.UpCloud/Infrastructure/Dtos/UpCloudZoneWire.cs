using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// One zone.
/// </summary>
/// <param name="Id">The zone id, such as <c>de-fra1</c>.</param>
internal sealed record UpCloudZoneWire(
    [property: JsonPropertyName("id")] string? Id);
