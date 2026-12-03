using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /1.3/server</c>.
/// </summary>
/// <param name="Server">The server to create.</param>
internal sealed record UpCloudCreateServerEnvelopeWire(
    [property: JsonPropertyName("server")] UpCloudCreateServerWire Server);
