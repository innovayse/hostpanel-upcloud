using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>PUT /1.3/server/{uuid}</c>.
/// </summary>
/// <param name="Server">The change.</param>
internal sealed record UpCloudModifyServerEnvelopeWire(
    [property: JsonPropertyName("server")] UpCloudModifyServerWire Server);
