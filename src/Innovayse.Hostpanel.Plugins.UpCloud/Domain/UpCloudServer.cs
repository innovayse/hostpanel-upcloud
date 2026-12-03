using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// An UpCloud server as the plugin reads it.
/// </summary>
/// <param name="Id">The platform's UUID of the server.</param>
/// <param name="Hostname">The host name of the server.</param>
/// <param name="State">The state the platform reports.</param>
/// <param name="Plan">The name of the plan the server is sized by; <c>custom</c> for a server sized by hand.</param>
/// <param name="Zone">The zone the server runs in.</param>
/// <param name="CoreNumber">The number of processor cores, or <see langword="null"/> when the answer has none.</param>
/// <param name="MemoryMebibytes">The memory of the server in MiB, or <see langword="null"/> when the answer has none.</param>
/// <param name="DiskGibibytes">The size of every disk of the server added up, in GiB, or <see langword="null"/> when the answer lists no disk.</param>
/// <param name="Ipv4Address">The first public IPv4 address, or <see langword="null"/> when there is none yet.</param>
/// <param name="Ipv6Address">The first public IPv6 address, or <see langword="null"/> when there is none.</param>
/// <param name="Labels">The labels of the server; empty when it has none.</param>
public sealed record UpCloudServer(
    Guid Id,
    string Hostname,
    UpCloudServerState State,
    string Plan,
    string Zone,
    int? CoreNumber,
    long? MemoryMebibytes,
    long? DiskGibibytes,
    string? Ipv4Address,
    string? Ipv6Address,
    IReadOnlyList<UpCloudLabel> Labels)
{
    /// <summary>
    /// Gets the remote access of the server, or <see langword="null"/> when the answer carries none.
    /// </summary>
    public UpCloudRemoteAccess? RemoteAccess { get; init; }

    /// <summary>
    /// Gets the UUIDs of the storages attached to the server as disks (not CD-ROMs), in the order the platform lists
    /// them; empty when the answer lists none, as a listing of servers does, and <see langword="null"/> when a disk has
    /// no well formed UUID, so the disks cannot be told apart.
    /// </summary>
    public IReadOnlyList<Guid>? DiskIds { get; init; } = [];

    /// <summary>
    /// Gets the provisioning reference of the server, its UUID as text.
    /// </summary>
    public string Reference => UpCloudReferences.Format(Id);

    /// <summary>
    /// Gets a value indicating whether the server is in no change: started or stopped. A server in
    /// <c>maintenance</c>, in <c>error</c> or in a state the plugin does not know is not acted on.
    /// </summary>
    public bool IsSettled => State is UpCloudServerState.Started or UpCloudServerState.Stopped;

    /// <summary>
    /// Gets the memory in bytes, or <see langword="null"/> when the answer has none.
    /// </summary>
    public long? MemoryBytes => MemoryMebibytes is { } mebibytes ? UpCloudUnits.FromMebibytes(mebibytes) : null;

    /// <summary>
    /// Gets the disk size in bytes, or <see langword="null"/> when the answer lists no disk.
    /// </summary>
    public long? DiskBytes => DiskGibibytes is { } gibibytes ? UpCloudUnits.FromGibibytes(gibibytes) : null;

    /// <summary>
    /// Tells the power state the host shows.
    /// </summary>
    /// <param name="suspended">Whether the host suspended the server.</param>
    /// <returns>
    /// <see cref="VirtualServerPowerState.Suspended"/> for a suspended server, running or stopped for a settled one,
    /// <see cref="VirtualServerPowerState.Provisioning"/> for one in maintenance, and <see langword="null"/> otherwise.
    /// </returns>
    public VirtualServerPowerState? PowerStateWhen(bool suspended)
    {
        if (suspended)
        {
            return VirtualServerPowerState.Suspended;
        }

        return State switch
        {
            UpCloudServerState.Started => VirtualServerPowerState.Running,
            UpCloudServerState.Stopped => VirtualServerPowerState.Stopped,
            UpCloudServerState.Maintenance => VirtualServerPowerState.Provisioning,
            UpCloudServerState.Error or UpCloudServerState.Unknown => null,
            _ => throw new InvalidOperationException("The state is a value this code does not handle."),
        };
    }
}
