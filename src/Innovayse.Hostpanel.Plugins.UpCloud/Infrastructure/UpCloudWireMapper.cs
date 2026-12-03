using System.Globalization;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure;

/// <summary>
/// Turns the Wire records into Domain types. It is the one place a vendor shape is read, so a missing member or a
/// malformed value is found here. A server without a UUID cannot be acted on and is thrown; a catalogue entry that is
/// incomplete is left out of the list.
/// </summary>
internal static class UpCloudWireMapper
{
    /// <summary>
    /// Maps a server.
    /// </summary>
    /// <param name="wire">The server as the platform described it.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The server.</returns>
    /// <exception cref="UpCloudApiException">The server has no well formed UUID.</exception>
    public static UpCloudServer ToServer(UpCloudServerWire? wire, string operation)
    {
        if (wire is null || !UpCloudReferences.TryParse(wire.Uuid?.ToLowerInvariant(), out var id))
        {
            throw new UpCloudApiException(UpCloudApiFailureKind.Unexpected, operation, "a server has no usable id");
        }

        var addresses = wire.IpAddresses?.IpAddress ?? [];
        return new UpCloudServer(
            id,
            wire.Hostname ?? string.Empty,
            UpCloudServerStates.Parse(wire.State),
            wire.Plan ?? string.Empty,
            wire.Zone ?? string.Empty,
            (int?)ParseCount(wire.CoreNumber),
            ParseCount(wire.MemoryAmount),
            DiskSize(wire.StorageDevices),
            PublicAddress(addresses, UpCloudQuery.Ipv4),
            PublicAddress(addresses, UpCloudQuery.Ipv6),
            ToLabels(wire.Labels))
        {
            RemoteAccess = ToRemoteAccess(wire),
            DiskIds = DiskIds(wire.StorageDevices),
        };
    }

    /// <summary>
    /// Maps the remote access of a server. A missing kind counts as VNC, the only kind the documentation lists; a port
    /// that is not a whole number maps to 0 so the access is not ready.
    /// </summary>
    /// <param name="wire">The server as the platform described it.</param>
    /// <returns>The remote access.</returns>
    private static UpCloudRemoteAccess ToRemoteAccess(UpCloudServerWire wire)
    {
        var port = int.TryParse(wire.RemoteAccessPort, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
        return new UpCloudRemoteAccess(
            string.Equals(wire.RemoteAccessEnabled, UpCloudQuery.YesWord, StringComparison.Ordinal),
            wire.RemoteAccessType is null || string.Equals(wire.RemoteAccessType, UpCloudQuery.Vnc, StringComparison.OrdinalIgnoreCase),
            wire.RemoteAccessHost ?? string.Empty,
            port,
            wire.RemoteAccessPassword is { Length: > 0 } password ? password : null);
    }

    /// <summary>
    /// Maps the plans of a listing, each name once.
    /// </summary>
    /// <param name="wire">The listing.</param>
    /// <returns>The complete plans.</returns>
    public static IReadOnlyList<UpCloudPlan> ToPlans(UpCloudPlansEnvelopeWire wire)
    {
        var plans = new List<UpCloudPlan>();
        foreach (var plan in wire.Plans?.Plan ?? [])
        {
            if (plan is
                {
                    Name: { } name,
                    CoreNumber: { } cores and > 0,
                    MemoryAmount: { } memory and > 0,
                    StorageSize: { } storage and >= 0,
                }
                && UpCloudPlanNames.IsValid(name)
                && plans.TrueForAll(known => known.Name != name))
            {
                plans.Add(new UpCloudPlan(name, cores, memory, storage, plan.StorageTier));
            }
        }

        return plans;
    }

    /// <summary>
    /// Maps the templates of a listing: the storages of type <c>template</c> that are online, each UUID once.
    /// </summary>
    /// <param name="wire">The listing.</param>
    /// <returns>The templates.</returns>
    public static IReadOnlyList<UpCloudTemplate> ToTemplates(UpCloudStoragesEnvelopeWire wire)
    {
        var templates = new List<UpCloudTemplate>();
        foreach (var storage in wire.Storages?.Storage ?? [])
        {
            if (storage.Type == UpCloudQuery.TemplateType
                && storage.State == UpCloudQuery.Online
                && !string.IsNullOrWhiteSpace(storage.Title)
                && UpCloudReferences.TryParse(storage.Uuid?.ToLowerInvariant(), out var id)
                && templates.TrueForAll(known => known.Id != id))
            {
                templates.Add(new UpCloudTemplate(id, storage.Title, storage.TemplateType == UpCloudQuery.CloudInit));
            }
        }

        return templates;
    }

    /// <summary>
    /// Maps the zones of a listing, each well formed id once.
    /// </summary>
    /// <param name="wire">The listing.</param>
    /// <returns>The zone ids.</returns>
    public static IReadOnlyList<string> ToZones(UpCloudZonesEnvelopeWire wire)
    {
        return (wire.Zones?.Zone ?? [])
            .Select(zone => zone.Id)
            .OfType<string>()
            .Where(UpCloudZones.IsValid)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Builds the body of a create.
    /// </summary>
    /// <param name="server">What to create.</param>
    /// <returns>The body.</returns>
    public static UpCloudCreateServerEnvelopeWire ToCreate(UpCloudNewServer server)
    {
        var label = UpCloudLabels.ForService(server.ServiceId);
        var keys = server.SshPublicKey is { } key ? new UpCloudSshKeysWire([key]) : null;
        var cloudInit = server.Template.IsCloudInit;
        return new UpCloudCreateServerEnvelopeWire(
            new UpCloudCreateServerWire(
                server.Zone,
                server.Name,
                server.Name,
                server.Plan.Name,
                new UpCloudLabelsWire([new UpCloudLabelWire(label.Key, label.Value)]),
                new UpCloudCreateStorageDevicesWire(
                [
                    new UpCloudCreateStorageDeviceWire(
                        UpCloudQuery.Clone,
                        server.Template.Reference,
                        server.Name,
                        server.Plan.StorageGibibytes,
                        server.Plan.StorageTier ?? string.Empty),
                ]),

                // A server created with an SSH key is reached with the key only, so no root password exists to leak. Only
                // a create without a key on a template that is not cloud-init gets a generated password, which comes
                // back in the answer once and nowhere else.
                new UpCloudLoginUserWire(
                    UpCloudQuery.RootUser,
                    keys is null && !cloudInit ? UpCloudQuery.YesWord : UpCloudQuery.NoWord,
                    keys),
                UpCloudQuery.NoDelivery,
                cloudInit ? UpCloudQuery.YesWord : UpCloudQuery.NoWord));
    }

    /// <summary>
    /// Builds the body of a rebuild. The detached disk is deleted, because UpCloud bills a storage until it is gone, and
    /// the root user gets the key and no password, because the answer of a rebuild carries none.
    /// </summary>
    /// <param name="rebuild">What to rebuild.</param>
    /// <returns>The body.</returns>
    public static UpCloudRebuildServerEnvelopeWire ToRebuild(UpCloudRebuild rebuild)
    {
        return new UpCloudRebuildServerEnvelopeWire(
            new UpCloudRebuildServerWire(
                UpCloudReferences.Format(rebuild.TemplateId),
                UpCloudReferences.Format(rebuild.DiskId),
                UpCloudQuery.YesWord,
                UpCloudQuery.NoDelivery,
                new UpCloudLoginUserWire(
                    UpCloudQuery.RootUser,
                    UpCloudQuery.NoWord,
                    new UpCloudSshKeysWire([rebuild.SshPublicKey]))));
    }

    /// <summary>
    /// Reads a count the platform sends as decimal text.
    /// </summary>
    /// <param name="text">The text, or <see langword="null"/>.</param>
    /// <returns>The count, or <see langword="null"/> when the text is not a non negative whole number that fits.</returns>
    private static long? ParseCount(string? text)
    {
        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value <= int.MaxValue
            ? value
            : null;
    }

    /// <summary>
    /// Adds up the sizes of the disks of a server.
    /// </summary>
    /// <param name="devices">The storage devices, or <see langword="null"/> when the answer has none.</param>
    /// <returns>The total in GiB, or <see langword="null"/> when no disk has a size.</returns>
    private static long? DiskSize(UpCloudStorageDevicesWire? devices)
    {
        var sizes = (devices?.StorageDevice ?? [])
            .Where(device => device.Type == UpCloudQuery.Disk && device.StorageSize is >= 0)
            .Select(device => device.StorageSize ?? 0)
            .ToList();
        return sizes.Count == 0 ? null : sizes.Sum();
    }

    /// <summary>
    /// Reads the UUIDs of the disks of a server. A disk without a well formed UUID cannot be told apart from another,
    /// so then no list is returned at all rather than one with a disk missing.
    /// </summary>
    /// <param name="devices">The storage devices, or <see langword="null"/> when the answer has none.</param>
    /// <returns>The UUIDs of the devices of type <c>disk</c>, in order, or <see langword="null"/> when one has no usable UUID.</returns>
    private static IReadOnlyList<Guid>? DiskIds(UpCloudStorageDevicesWire? devices)
    {
        var ids = new List<Guid>();
        foreach (var device in devices?.StorageDevice ?? [])
        {
            if (device.Type != UpCloudQuery.Disk)
            {
                continue;
            }

            if (!UpCloudReferences.TryParse(device.Storage?.ToLowerInvariant(), out var id))
            {
                return null;
            }

            ids.Add(id);
        }

        return ids;
    }

    /// <summary>
    /// Finds the first public address of a family.
    /// </summary>
    /// <param name="addresses">The addresses of the server.</param>
    /// <param name="family">The family, <c>IPv4</c> or <c>IPv6</c>.</param>
    /// <returns>The address, or <see langword="null"/> when there is none.</returns>
    private static string? PublicAddress(IReadOnlyList<UpCloudIpAddressWire> addresses, string family)
    {
        return addresses
            .FirstOrDefault(address => address.Access == UpCloudQuery.PublicAccess
                && address.Family == family
                && !string.IsNullOrWhiteSpace(address.Address))
            ?.Address;
    }

    /// <summary>
    /// Maps the labels of a server, leaving out a label without a key.
    /// </summary>
    /// <param name="labels">The labels, or <see langword="null"/>.</param>
    /// <returns>The labels.</returns>
    private static IReadOnlyList<UpCloudLabel> ToLabels(UpCloudLabelsWire? labels)
    {
        return (labels?.Label ?? [])
            .Where(label => !string.IsNullOrEmpty(label.Key))
            .Select(label => new UpCloudLabel(label.Key ?? string.Empty, label.Value ?? string.Empty))
            .ToList();
    }
}
