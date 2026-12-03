using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The list of a storage listing.
/// </summary>
/// <param name="Storage">The storages.</param>
internal sealed record UpCloudStorageListWire(
    [property: JsonPropertyName("storage")] IReadOnlyList<UpCloudStorageWire>? Storage);
