using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The disks of a create.
/// </summary>
/// <param name="StorageDevice">The disks.</param>
internal sealed record UpCloudCreateStorageDevicesWire(
    [property: JsonPropertyName("storage_device")] IReadOnlyList<UpCloudCreateStorageDeviceWire> StorageDevice);
