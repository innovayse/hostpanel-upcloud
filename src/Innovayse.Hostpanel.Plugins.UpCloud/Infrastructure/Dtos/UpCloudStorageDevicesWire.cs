using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The disks of a server.
/// </summary>
/// <param name="StorageDevice">The disks.</param>
internal sealed record UpCloudStorageDevicesWire(
    [property: JsonPropertyName("storage_device")] IReadOnlyList<UpCloudStorageDeviceWire>? StorageDevice);
