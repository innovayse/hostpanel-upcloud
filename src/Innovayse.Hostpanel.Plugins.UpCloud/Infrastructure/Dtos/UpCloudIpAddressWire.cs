using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// One address of a server.
/// </summary>
/// <param name="Access"><c>public</c>, <c>private</c> or <c>utility</c>.</param>
/// <param name="Address">The address.</param>
/// <param name="Family"><c>IPv4</c> or <c>IPv6</c>.</param>
internal sealed record UpCloudIpAddressWire(
    [property: JsonPropertyName("access")] string? Access,
    [property: JsonPropertyName("address")] string? Address,
    [property: JsonPropertyName("family")] string? Family);
