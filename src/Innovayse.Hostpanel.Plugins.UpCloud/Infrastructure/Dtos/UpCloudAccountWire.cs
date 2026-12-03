using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The account the credentials belong to.
/// </summary>
/// <param name="Username">The user name.</param>
internal sealed record UpCloudAccountWire(
    [property: JsonPropertyName("username")] string? Username);
