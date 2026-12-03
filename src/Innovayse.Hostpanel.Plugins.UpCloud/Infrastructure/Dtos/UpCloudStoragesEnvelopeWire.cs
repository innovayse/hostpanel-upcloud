using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>GET /1.3/storage/template</c>.
/// </summary>
/// <param name="Storages">The list.</param>
internal sealed record UpCloudStoragesEnvelopeWire(
    [property: JsonPropertyName("storages")] UpCloudStorageListWire? Storages);
