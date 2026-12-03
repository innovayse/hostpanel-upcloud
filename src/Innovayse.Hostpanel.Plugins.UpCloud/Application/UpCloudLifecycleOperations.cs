using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Application;

/// <summary>
/// Create, terminate, rebuild, change plan and reset the root password. A create is keyed on the
/// <c>hostpanel_service</c> label: a server that carries the label of the same service is the earlier attempt and is
/// answered <c>AlreadyApplied</c>, so a retry after a lost answer never pays for a second server. A terminate stops the
/// server and deletes it with its storages, because UpCloud bills a server and its disks until they are gone, and a
/// server is only treated as gone when the platform itself answers <c>SERVER_NOT_FOUND</c>.
/// </summary>
internal sealed class UpCloudLifecycleOperations
{
    /// <summary>
    /// Structured logger; it receives only service ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The marks of the servers: a plan change and a rebuild are refused for a suspended one, a rebuild in flight is
    /// remembered by the disk it replaces, and a deleted server loses its marks.
    /// </summary>
    private readonly IUpCloudMarks _marks;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="marks">The marks of the servers.</param>
    public UpCloudLifecycleOperations(ILogger logger, IUpCloudMarks marks)
    {
        _logger = logger;
        _marks = marks;
    }

    /// <summary>
    /// Creates a server, or finds the one an earlier attempt created.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="context">The create.</param>
    /// <param name="zoneSetting">The zone of the plugin settings, or <see langword="null"/> when it is empty.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The server (with <c>SshKeyOnly</c> and no password when the create carries an SSH key, otherwise with the root
    /// password UpCloud generated), or a refusal: <c>NameInvalid</c>, <c>PackageUnknown</c>,
    /// <c>ImageUnknown</c>, <c>LimitReached</c> (no credit or an account limit), <c>AccessDenied</c>, or <c>Other</c>
    /// for an unknown zone, a malformed SSH key or a cloud-init template without a key. An earlier attempt is
    /// answered <c>AlreadyApplied</c> with no password and <c>SshKeyOnly</c> (a create with a key) or
    /// <c>PasswordUnknown</c>, because the platform returns a generated password once.
    /// </returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateAsync(
        IUpCloudApi api,
        VirtualServerCreateContext context,
        string? zoneSetting,
        CancellationToken ct)
    {
        if (!UpCloudNames.IsValid(context.Name))
        {
            return Refused(PanelRefusalReason.NameInvalid);
        }

        if (!UpCloudPlanNames.IsValid(context.Plan.Name))
        {
            return Refused(PanelRefusalReason.PackageUnknown);
        }

        if (!UpCloudReferences.TryParse(context.ImageId, out var templateId))
        {
            return Refused(PanelRefusalReason.ImageUnknown);
        }

        if (context.SshPublicKey is { } key && !UpCloudSshKeys.IsValid(key))
        {
            return Refused(PanelRefusalReason.Other);
        }

        var zone = UpCloudZones.Choose(context.LocationId, context.ProductOptions, zoneSetting);
        if (zone is null || !UpCloudZones.IsValid(zone))
        {
            return Refused(PanelRefusalReason.Other);
        }

        // The label is looked up before anything is checked against the catalogue, so a retry finds its server even
        // when the plan or the template has been withdrawn since the first attempt.
        var existing = await api.FindServersOfServiceAsync(context.Service.ServiceId, ct);
        if (existing.Failure is { } lookup)
        {
            return Refused(UpCloudErrors.ToRefusal(lookup));
        }

        if (existing.Value.Count > 0)
        {
            return await EarlierAttemptAsync(api, existing.Value[0], context.SshPublicKey is not null, ct);
        }

        var checkedFor = await CheckCatalogueAsync(api, zone, context.Plan.Name, templateId, context.SshPublicKey, ct);
        if (checkedFor is not { Plan: { } plan, Template: { } template })
        {
            return Refused(checkedFor.Refusal ?? PanelRefusalReason.Other);
        }

        var created = await api.CreateServerAsync(
            new UpCloudNewServer(
                context.Name,
                zone,
                plan,
                template,
                context.Service.ServiceId,
                context.SshPublicKey),
            ct);
        if (created.Failure is { } failure)
        {
            // The template was found a moment ago; a not found now means it was withdrawn in between.
            return failure == UpCloudFailure.NotFound
                ? Refused(PanelRefusalReason.ImageUnknown)
                : Refused(UpCloudErrors.ToRefusal(failure));
        }

        _logger.LogInformation("UpCloud server created for service {ServiceId}.", context.Service.ServiceId);
        var server = created.Value.Server;

        // With an SSH key the server has no root password, and whatever the answer carries is not passed on.
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.Done(
            context.SshPublicKey is null
                ? new VirtualServerInstance(server.Reference, server.Ipv4Address, server.Ipv6Address, created.Value.Password)
                : new VirtualServerInstance(server.Reference, server.Ipv4Address, server.Ipv6Address, null) { SshKeyOnly = true });
    }

    /// <summary>
    /// Deletes a server for good, with its storages and their backups.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c> when the server was deleted now, <c>AlreadyApplied</c> when the platform holds no such server
    /// (or the host never got a reference), <c>Pending</c> when the server did not stop within the wait, <c>Refused</c>
    /// when the platform refused and the server is still there.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, or the server is in maintenance or in error.
    /// </exception>
    public async Task<PanelActionResult> TerminateAsync(IUpCloudApi api, PanelService service, CancellationToken ct)
    {
        if (!UpCloudReferences.TryParse(service.ProvisioningRef, out var id))
        {
            return PanelActionResult.AlreadyDone();
        }

        var loaded = await api.GetServerAsync(id, ct);
        if (loaded.Failure is { } readFailure)
        {
            return await GoneOrRefusedAsync(id, readFailure, ct);
        }

        var server = loaded.Value;
        UpCloudServerAccess.RequireSettled(server);
        if (server.State == UpCloudServerState.Started)
        {
            // UpCloud deletes only a stopped server. The disk is deleted next, so nothing is lost by cutting the power
            // instead of waiting for the operating system.
            var stopped = await api.StopAsync(id, true, ct);
            if (stopped.Failure is { } stopFailure)
            {
                return await GoneOrRefusedAsync(id, stopFailure, ct);
            }
        }

        var deleted = await api.DeleteServerAsync(id, ct);
        if (deleted.Failure is { } deleteFailure)
        {
            return await GoneOrRefusedAsync(id, deleteFailure, ct);
        }

        await _marks.ClearAsync(id, ct);
        _logger.LogInformation("UpCloud server of service {ServiceId} deleted.", service.ServiceId);
        return PanelActionResult.Done();
    }

    /// <summary>
    /// Rebuilds a server with <c>POST /1.3/server/{uuid}/rebuild</c>: a running server is stopped hard (its disk is
    /// erased next), its one disk is detached and deleted, a clone of the template takes its place, and the root user
    /// gets the SSH key of the context. The answer of the platform carries no root password and the plugin asks for none,
    /// so a rebuild needs <see cref="VirtualServerRebuildContext.SshPublicKey"/> and
    /// <see cref="VirtualServerRebuildContext.RootPassword"/> is not applied.
    /// <para>
    /// Before the call the plugin writes the <see cref="UpCloudMark.Rebuilding"/> mark with the UUID of the disk it
    /// replaces. A repeated rebuild reads the mark first: while the server is in maintenance it throws, so the host asks
    /// again later; once the server is settled and the disk is gone, the rebuild is answered <c>AlreadyApplied</c> and
    /// the mark is cleared; when the disk is still attached, the earlier call never took effect and is sent again. The
    /// same disk is therefore never wiped twice.
    /// </para>
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="context">The server, the image and the SSH key.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c> once the platform accepted the rebuild, <c>AlreadyApplied</c> for a rebuild an earlier call
    /// carried out, both with no generated password; <c>NotFound</c> for a server the account does not hold;
    /// <c>AccessDenied</c> for a suspended server; <c>ImageUnknown</c> for an image that is no online public template;
    /// <c>Other</c> without a well formed SSH key, or for a server that has no disk, more than one, or a disk without an id.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, the server is changing state (a rebuild in
    /// flight among others), it did not stop within the wait, the mark the plugin wrote cannot be read back, or a rebuild in
    /// flight cannot be checked against the disks.
    /// </exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> RebuildAsync(
        IUpCloudApi api,
        VirtualServerRebuildContext context,
        CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, context.Service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ValueFor<VirtualServerRootPassword>(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct))
        {
            return UpCloudServerAccess.Suspended<VirtualServerRootPassword>();
        }

        // An earlier attempt is settled before anything about this one is checked, so a retry never wipes a new disk.
        if (await EarlierRebuildIsDoneAsync(server, ct))
        {
            return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.AlreadyDone(new VirtualServerRootPassword(null) { SshKeyOnly = true });
        }

        if (!UpCloudReferences.TryParse(context.ImageId, out var templateId))
        {
            return RebuildRefused(PanelRefusalReason.ImageUnknown);
        }

        if (context.SshPublicKey is not { } key || !UpCloudSshKeys.IsValid(key))
        {
            return RebuildRefused(PanelRefusalReason.Other);
        }

        UpCloudServerAccess.RequireSettled(server);
        if (server.DiskIds is not [var disk])
        {
            // Which disk holds the operating system is not something the plugin can tell for sure; it wipes none.
            return RebuildRefused(PanelRefusalReason.Other);
        }

        var templates = await api.ListTemplatesAsync(ct);
        if (templates.Failure is { } templatesFailure)
        {
            return RebuildRefused(UpCloudErrors.ToRefusal(templatesFailure));
        }

        if (templates.Value.All(template => template.Id != templateId))
        {
            return RebuildRefused(PanelRefusalReason.ImageUnknown);
        }

        if (server.State == UpCloudServerState.Started)
        {
            var stopped = await api.StopAsync(server.Id, true, ct);
            if (stopped.Failure is { } stopFailure)
            {
                return RebuildStopFailed(stopFailure);
            }
        }

        await _marks.WriteAsync(server.Id, UpCloudMark.Rebuilding, UpCloudReferences.Format(disk), ct);
        var rebuilt = await api.RebuildServerAsync(new UpCloudRebuild(server.Id, templateId, disk, key), ct);
        if (rebuilt.Failure is { } failure)
        {
            // A clear refusal is final: the platform changed nothing, so nothing is left to recognise later.
            await _marks.SetAsync(server.Id, UpCloudMark.Rebuilding, false, ct);
            return UpCloudServerAccess.ValueFor<VirtualServerRootPassword>(failure);
        }

        _logger.LogInformation("UpCloud server of service {ServiceId} is being rebuilt.", context.Service.ServiceId);
        return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Done(new VirtualServerRootPassword(null) { SshKeyOnly = true });
    }

    /// <summary>
    /// Moves a server to another plan. The plan sets the processor cores and the memory; the disk is a storage of its own
    /// and keeps its size. UpCloud lowers the cores or the memory of a stopped server only, so a smaller plan for a
    /// running server is refused with <c>Other</c> and the client stops the server first.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="context">The server and the plan.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> for a server already on the plan, <c>PackageUnknown</c> for a plan the platform does not
    /// list, <c>Pending</c> when the platform had not shown the move when the wait ended, otherwise the outcome.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, or the server is changing state.
    /// </exception>
    public async Task<PanelActionResult> ChangePlanAsync(
        IUpCloudApi api,
        PanelChangePackageContext context,
        CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, context.Service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct))
        {
            return UpCloudServerAccess.Suspended();
        }

        if (server.Plan == context.Package.Name)
        {
            return server.IsSettled ? PanelActionResult.AlreadyDone() : PanelActionResult.Pending();
        }

        UpCloudServerAccess.RequireSettled(server);
        if (!UpCloudPlanNames.IsValid(context.Package.Name))
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var plans = await api.ListPlansAsync(ct);
        if (plans.Failure is { } plansFailure)
        {
            return UpCloudServerAccess.ActionFor(plansFailure);
        }

        var plan = plans.Value.FirstOrDefault(candidate => candidate.Name == context.Package.Name);
        if (plan is null)
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        if (server.State == UpCloudServerState.Started && Shrinks(server, plan))
        {
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        var moved = await api.ChangePlanAsync(server.Id, plan.Name, ct);
        if (moved.Failure is null)
        {
            _logger.LogInformation(
                "UpCloud server of service {ServiceId} moved to another plan.",
                context.Service.ServiceId);
        }

        return UpCloudServerAccess.ActionFor(moved, PanelActionResult.Done());
    }

    /// <summary>
    /// Answers a reset of the root password. UpCloud API 1.3 has no call that sets the password of an existing server,
    /// so a server the account holds is answered <c>NotSupported</c>.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="context">The server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>NotFound</c> for a server the account does not hold, otherwise <c>NotSupported</c>.</returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetRootPasswordAsync(
        IUpCloudApi api,
        PanelChangePasswordContext context,
        CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, context.Service, ct);
        return loaded.Failure is { } missing
            ? UpCloudServerAccess.ValueFor<VirtualServerRootPassword>(missing)
            : ValueResult<VirtualServerRootPassword, PanelRefusalReason>.NotSupported();
    }

    /// <summary>
    /// Builds a refused rebuild.
    /// </summary>
    /// <param name="reason">Why.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<VirtualServerRootPassword, PanelRefusalReason> RebuildRefused(PanelRefusalReason reason)
    {
        return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Refused(reason);
    }

    /// <summary>
    /// Answers a rebuild whose stop failed. A stop the platform accepted and did not show within the wait leaves the
    /// server changing state, so it is thrown and the host asks again.
    /// </summary>
    /// <param name="failure">The failure of the stop.</param>
    /// <returns><c>NotFound</c> for a missing server, otherwise a refusal.</returns>
    /// <exception cref="UpCloudApiException">The stop did not finish within the wait.</exception>
    private static ValueResult<VirtualServerRootPassword, PanelRefusalReason> RebuildStopFailed(UpCloudFailure failure)
    {
        return failure == UpCloudFailure.Unfinished
            ? throw new UpCloudApiException(
                UpCloudApiFailureKind.Unsettled,
                "the server did not stop within the wait before the rebuild")
            : UpCloudServerAccess.ValueFor<VirtualServerRootPassword>(failure);
    }

    /// <summary>
    /// Settles the <see cref="UpCloudMark.Rebuilding"/> mark of a server, the trace of an earlier rebuild.
    /// </summary>
    /// <param name="server">The server as just read.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <see langword="true"/> when the earlier rebuild replaced its disk, and the mark is cleared;
    /// <see langword="false"/> when there is no mark, or the disk is still attached and the rebuild may be sent again.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The server is changing state, so the earlier rebuild may still be running, the mark holds no UUID, or the read
    /// shows no disk the plugin can tell apart.
    /// </exception>
    private async Task<bool> EarlierRebuildIsDoneAsync(UpCloudServer server, CancellationToken ct)
    {
        var mark = await _marks.ReadAsync(server.Id, UpCloudMark.Rebuilding, ct);
        if (mark is null)
        {
            return false;
        }

        if (!UpCloudReferences.TryParse(mark, out var replaced))
        {
            // Only this plugin writes the store; a value it cannot read is never guessed at.
            throw new UpCloudApiException(UpCloudApiFailureKind.Unexpected, "the rebuild mark of the server holds no disk id");
        }

        UpCloudServerAccess.RequireSettled(server);
        if (server.DiskIds is not { Count: > 0 } disks)
        {
            // A read that shows no disk, or disks without ids, cannot prove the old disk is gone.
            throw new UpCloudApiException(UpCloudApiFailureKind.Unexpected, "the disks of the server cannot be told apart");
        }

        if (disks.Contains(replaced))
        {
            return false;
        }

        await _marks.SetAsync(server.Id, UpCloudMark.Rebuilding, false, ct);
        return true;
    }

    /// <summary>
    /// Builds a refused create.
    /// </summary>
    /// <param name="reason">Why.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<VirtualServerInstance, PanelRefusalReason> Refused(PanelRefusalReason reason)
    {
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.Refused(reason);
    }

    /// <summary>
    /// Tells whether a plan gives a server fewer cores or less memory than it has.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="plan">The plan it would move to.</param>
    /// <returns><see langword="true"/> when the cores or the memory would go down, or are not known.</returns>
    private static bool Shrinks(UpCloudServer server, UpCloudPlan plan)
    {
        if (server.CoreNumber is not { } cores || server.MemoryMebibytes is not { } memory)
        {
            return true;
        }

        return plan.CoreNumber < cores || plan.MemoryMebibytes < memory;
    }

    /// <summary>
    /// Answers a create that found a server with the label of its service: the earlier attempt. It is read again for
    /// its addresses, which the listing does not carry.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="earlier">The server that carries the label.</param>
    /// <param name="withKey">Whether the create carries an SSH key, so the earlier server has no root password.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> with the reference and <c>SshKeyOnly</c> for a create with a key; otherwise with
    /// <c>PasswordUnknown</c>: the password was returned once, by the call that created the server.
    /// </returns>
    /// <exception cref="UpCloudApiException">The server cannot be read.</exception>
    private static async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> EarlierAttemptAsync(
        IUpCloudApi api,
        UpCloudServer earlier,
        bool withKey,
        CancellationToken ct)
    {
        var read = await api.GetServerAsync(earlier.Id, ct);
        if (read.Failure is not null)
        {
            // Listed a moment ago and gone or hidden now: the host asks again and the next answer is final.
            throw new UpCloudApiException(
                UpCloudApiFailureKind.Unsettled,
                "the server of an earlier attempt could not be read");
        }

        var server = read.Value;
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.AlreadyDone(
            new VirtualServerInstance(server.Reference, server.Ipv4Address, server.Ipv6Address, null)
            {
                PasswordUnknown = !withKey,
                SshKeyOnly = withKey,
            });
    }

    /// <summary>
    /// Checks the zone, the plan and the template of a create against the catalogue of the platform.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="zone">The zone id.</param>
    /// <param name="planName">The plan name.</param>
    /// <param name="templateId">The UUID of the template.</param>
    /// <param name="sshPublicKey">The SSH key of the create, or <see langword="null"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The plan and the template, or the refusal.</returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    private static async Task<UpCloudCatalogueCheck> CheckCatalogueAsync(
        IUpCloudApi api,
        string zone,
        string planName,
        Guid templateId,
        string? sshPublicKey,
        CancellationToken ct)
    {
        var zones = await api.ListZonesAsync(ct);
        if (zones.Failure is { } zonesFailure)
        {
            return UpCloudCatalogueCheck.Refuse(UpCloudErrors.ToRefusal(zonesFailure));
        }

        if (!zones.Value.Contains(zone, StringComparer.Ordinal))
        {
            return UpCloudCatalogueCheck.Refuse(PanelRefusalReason.Other);
        }

        var plans = await api.ListPlansAsync(ct);
        if (plans.Failure is { } plansFailure)
        {
            return UpCloudCatalogueCheck.Refuse(UpCloudErrors.ToRefusal(plansFailure));
        }

        var plan = plans.Value.FirstOrDefault(candidate => candidate.Name == planName);
        if (plan is null || !plan.HasDisk)
        {
            return UpCloudCatalogueCheck.Refuse(PanelRefusalReason.PackageUnknown);
        }

        var templates = await api.ListTemplatesAsync(ct);
        if (templates.Failure is { } templatesFailure)
        {
            return UpCloudCatalogueCheck.Refuse(UpCloudErrors.ToRefusal(templatesFailure));
        }

        var template = templates.Value.FirstOrDefault(candidate => candidate.Id == templateId);
        if (template is null)
        {
            return UpCloudCatalogueCheck.Refuse(PanelRefusalReason.ImageUnknown);
        }

        // A cloud-init template is reached with an SSH key; the plugin does not rely on a password for it.
        return template.IsCloudInit && sshPublicKey is null
            ? UpCloudCatalogueCheck.Refuse(PanelRefusalReason.Other)
            : UpCloudCatalogueCheck.Accept(plan, template);
    }

    /// <summary>
    /// Answers a terminate whose call was refused: the server is gone, or it is still there.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="failure">The failure.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a server that is gone, otherwise the answer for the failure.</returns>
    private async Task<PanelActionResult> GoneOrRefusedAsync(Guid id, UpCloudFailure failure, CancellationToken ct)
    {
        if (failure != UpCloudFailure.NotFound)
        {
            return UpCloudServerAccess.ActionFor(failure);
        }

        await _marks.ClearAsync(id, ct);
        return PanelActionResult.AlreadyDone();
    }
}
