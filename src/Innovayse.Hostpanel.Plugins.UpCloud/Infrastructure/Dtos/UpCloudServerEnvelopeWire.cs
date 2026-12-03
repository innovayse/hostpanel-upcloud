using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>GET /1.3/server/{uuid}</c> and of a create answer.
/// </summary>
/// <param name="Server">The server.</param>
internal sealed record UpCloudServerEnvelopeWire(
    [property: JsonPropertyName("server")] UpCloudServerWire? Server);
