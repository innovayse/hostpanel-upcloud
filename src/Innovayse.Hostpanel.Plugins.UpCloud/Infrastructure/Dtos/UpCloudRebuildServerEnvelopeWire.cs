using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST /1.3/server/{uuid}/rebuild</c>.
/// </summary>
/// <param name="ServerRebuild">The rebuild.</param>
internal sealed record UpCloudRebuildServerEnvelopeWire(
    [property: JsonPropertyName("server_rebuild")] UpCloudRebuildServerWire ServerRebuild);
