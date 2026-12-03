using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// One disk of a server.
/// </summary>
/// <param name="Type"><c>disk</c> or <c>cdrom</c>.</param>
/// <param name="StorageSize">The size in GiB.</param>
/// <param name="Storage">The UUID of the storage.</param>
internal sealed record UpCloudStorageDeviceWire(
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("storage_size")] long? StorageSize,
    [property: JsonPropertyName("storage")] string? Storage = null);
