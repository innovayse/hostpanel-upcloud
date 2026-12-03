using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// A server as UpCloud describes it. The documentation shows <c>core_number</c> and <c>memory_amount</c> of a server as text, so they are read as text and parsed in one place.
/// </summary>
/// <param name="Uuid">The UUID of the server.</param>
/// <param name="Hostname">The host name.</param>
/// <param name="State">The state word: <c>started</c>, <c>stopped</c>, <c>maintenance</c> or <c>error</c>.</param>
/// <param name="Plan">The plan name, or <c>custom</c>.</param>
/// <param name="Zone">The zone id.</param>
/// <param name="CoreNumber">The number of cores, as decimal text.</param>
/// <param name="MemoryAmount">The memory in MiB, as decimal text.</param>
/// <param name="Labels">The labels.</param>
/// <param name="IpAddresses">The addresses; only in the details of one server.</param>
/// <param name="StorageDevices">The disks; only in the details of one server.</param>
/// <param name="Password">The root password the platform generated; only in the answer of a create. Secret.</param>
/// <param name="RemoteAccessEnabled"><c>yes</c> or <c>no</c>.</param>
/// <param name="RemoteAccessType">The kind of remote access; <c>vnc</c> is the only one documented.</param>
/// <param name="RemoteAccessHost">The host a VNC client connects to.</param>
/// <param name="RemoteAccessPort">The port a VNC client connects to, shown as text.</param>
/// <param name="RemoteAccessPassword">The VNC password. Secret.</param>
internal sealed record UpCloudServerWire(
    [property: JsonPropertyName("uuid")] string? Uuid,
    [property: JsonPropertyName("hostname")] string? Hostname,
    [property: JsonPropertyName("state")] string? State,
    [property: JsonPropertyName("plan")] string? Plan,
    [property: JsonPropertyName("zone")] string? Zone,
    [property: JsonPropertyName("core_number")] string? CoreNumber,
    [property: JsonPropertyName("memory_amount")] string? MemoryAmount,
    [property: JsonPropertyName("labels")] UpCloudLabelsWire? Labels,
    [property: JsonPropertyName("ip_addresses")] UpCloudIpAddressesWire? IpAddresses,
    [property: JsonPropertyName("storage_devices")] UpCloudStorageDevicesWire? StorageDevices,
    [property: JsonPropertyName("password")] string? Password,
    [property: JsonPropertyName("remote_access_enabled")] string? RemoteAccessEnabled = null,
    [property: JsonPropertyName("remote_access_type")] string? RemoteAccessType = null,
    [property: JsonPropertyName("remote_access_host")] string? RemoteAccessHost = null,
    [property: JsonPropertyName("remote_access_port")] string? RemoteAccessPort = null,
    [property: JsonPropertyName("remote_access_password")] string? RemoteAccessPassword = null)
{
    /// <summary>
    /// Describes the server without the password, so a failed assertion or a log line cannot leak it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"UpCloudServerWire {{ Uuid = {Uuid}, State = {State}, Password = *** }}";
    }
}
