using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The addresses of a server.
/// </summary>
/// <param name="IpAddress">The addresses.</param>
internal sealed record UpCloudIpAddressesWire(
    [property: JsonPropertyName("ip_address")] IReadOnlyList<UpCloudIpAddressWire>? IpAddress);
