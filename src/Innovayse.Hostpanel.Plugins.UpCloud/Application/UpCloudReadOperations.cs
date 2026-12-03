using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Application;

/// <summary>
/// The reads: usage, console, the plan and template lists, the server listing and the connection test. None of them
/// changes a server.
/// </summary>
internal sealed class UpCloudReadOperations
{
    /// <summary>
    /// The clock the usage figures are stamped with.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The marks of the servers, which say whether one is suspended.
    /// </summary>
    private readonly IUpCloudMarks _marks;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="time">The clock the usage figures are stamped with.</param>
    /// <param name="marks">The marks of the servers.</param>
    public UpCloudReadOperations(TimeProvider time, IUpCloudMarks marks)
    {
        _time = time;
        _marks = marks;
    }

    /// <summary>
    /// Reads the figures the platform reports for a server: the power state, the memory and the size of its disks.
    /// UpCloud API 1.3 reports no processor load, no memory or disk in use and no traffic used, so those figures are
    /// absent, and the traffic allowance is left out because the documentation gives no unit for it.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The figures, or <c>NotFound</c>.</returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerUsage, PanelRefusalReason>> UsageAsync(
        IUpCloudApi api,
        PanelService service,
        CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ValueFor<VirtualServerUsage>(missing);
        }

        var server = loaded.Value;
        var suspended = await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct);
        return ValueResult<VirtualServerUsage, PanelRefusalReason>.Done(
            new VirtualServerUsage(
                server.PowerStateWhen(suspended),
                null,
                null,
                server.MemoryBytes,
                null,
                server.DiskBytes,
                null,
                null,
                _time.GetUtcNow()));
    }

    /// <summary>
    /// Answers a console request with the VNC endpoint of the server: the host, the port and the password of its
    /// remote access. Access that is already on, of the VNC kind and complete is answered as it is, with the password
    /// the platform reports. Otherwise it is turned on with a fresh random password the client chooses, as the API
    /// requires; no stop is needed for that. A server the host has suspended is refused, because whoever opens the
    /// console controls the server. The platform states no expiry, so none is reported, and the password is never
    /// logged.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The console, <c>NotFound</c> for a server the account does not hold, <c>AccessDenied</c> for a suspended one,
    /// <c>NotSupported</c> when the server's remote access is of a kind other than VNC, otherwise a refusal.
    /// </returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerConsole, PanelRefusalReason>> ConsoleAsync(
        IUpCloudApi api,
        PanelService service,
        CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ValueFor<VirtualServerConsole>(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct))
        {
            return UpCloudServerAccess.Suspended<VirtualServerConsole>();
        }

        if (server.RemoteAccess is { IsVnc: false })
        {
            return ValueResult<VirtualServerConsole, PanelRefusalReason>.NotSupported();
        }

        var access = server.RemoteAccess;
        if (access is not { IsReady: true })
        {
            UpCloudServerAccess.RequireSettled(server);
            var enabled = await api.EnableRemoteAccessAsync(server.Id, UpCloudRemoteAccessPasswords.Generate(), ct);
            if (enabled.Failure is { } failure)
            {
                return UpCloudServerAccess.ValueFor<VirtualServerConsole>(failure);
            }

            access = enabled.Value;
        }

        return ValueResult<VirtualServerConsole, PanelRefusalReason>.Done(
            VirtualServerConsole.FromEndpoint(
                new VirtualServerConsoleEndpoint(VirtualServerConsoleProtocol.Vnc, access.Host, access.Port, access.Password),
                null));
    }

    /// <summary>
    /// Lists the templates a server can be created from.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every template once, its UUID as the image id, or a refusal.</returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>> ListImagesAsync(
        IUpCloudApi api,
        CancellationToken ct)
    {
        var templates = await api.ListTemplatesAsync(ct);
        if (templates.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Refused(
                UpCloudErrors.ToRefusal(failure));
        }

        IReadOnlyList<VirtualServerImage> images = templates.Value
            .Select(template => new VirtualServerImage(template.Reference, template.Title))
            .ToList();
        return ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Done(images);
    }

    /// <summary>
    /// Lists the zones the account may create servers in, each as a location. UpCloud states no country or city in the
    /// zone list and no plan that is missing from a zone, so those are left unset and every plan is read as available.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every zone once, its id as the location id, or a refusal.</returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>> ListLocationsAsync(
        IUpCloudApi api,
        CancellationToken ct)
    {
        var zones = await api.ListZonesAsync(ct);
        if (zones.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Refused(
                UpCloudErrors.ToRefusal(failure));
        }

        IReadOnlyList<VirtualServerLocation> locations = zones.Value
            .Select(zone => new VirtualServerLocation(zone, zone, null, null, null))
            .ToList();
        return ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Done(locations);
    }

    /// <summary>
    /// Lists the plans a server can be created on: those that include a disk, because a server is created from a
    /// template cloned to the disk of the plan.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every plan once, or a refusal.</returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>> ListPlansAsync(
        IUpCloudApi api,
        CancellationToken ct)
    {
        var plans = await api.ListPlansAsync(ct);
        if (plans.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>.Refused(
                UpCloudErrors.ToRefusal(failure));
        }

        IReadOnlyList<VirtualServerPlan> listed = plans.Value
            .Where(plan => plan.HasDisk)
            .Select(plan => new VirtualServerPlan(
                plan.Name,
                plan.CoreNumber,
                UpCloudUnits.FromMebibytes(plan.MemoryMebibytes),
                UpCloudUnits.FromGibibytes(plan.StorageGibibytes)))
            .ToList();
        return ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>.Done(listed);
    }

    /// <summary>
    /// Lists one page of the servers of the account.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="cursor">The cursor of the previous page, or <see langword="null"/> for the first page.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The page, or a refusal: <c>Other</c> for a cursor this plugin cannot have handed out, refused before any
    /// request is sent.
    /// </returns>
    /// <exception cref="UpCloudApiException">The platform answered something that leaves the outcome unknown.</exception>
    public async Task<PanelAccountListResult> ListServersAsync(IUpCloudApi api, string? cursor, CancellationToken ct)
    {
        if (!UpCloudPaging.TryReadCursor(cursor, out var offset))
        {
            return PanelAccountListResult.Refused(PanelRefusalReason.Other);
        }

        var listed = await api.ListServersAsync(offset, ct);
        if (listed.Failure is { } failure)
        {
            return PanelAccountListResult.Refused(UpCloudErrors.ToRefusal(failure));
        }

        var accounts = new List<PanelAccount>();
        foreach (var server in listed.Value.Items)
        {
            var suspended = await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct);
            accounts.Add(new PanelAccount(
                server.Reference,
                server.Hostname,
                suspended ? PanelAccountStatus.Suspended : PanelAccountStatus.Active,
                server.Plan,
                null));
        }

        return PanelAccountListResult.Page(accounts, listed.Value.NextCursor);
    }

    /// <summary>
    /// Checks that the credentials are accepted by reading the account. It never throws for a platform that cannot be
    /// reached: that is the answer it exists to give. UpCloud reports no version and the account call no server count,
    /// so neither is returned.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Connected</c>, <c>AuthenticationFailed</c> when the credentials are refused, <c>Unreachable</c> otherwise.
    /// </returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(IUpCloudApi api, CancellationToken ct)
    {
        try
        {
            var checkedAccount = await api.CheckAccountAsync(ct);
            return checkedAccount.Failure switch
            {
                null => PanelConnectionTestResult.Connected(null, null),
                UpCloudFailure.AccessDenied => PanelConnectionTestResult.Failed(
                    PanelConnectionOutcome.AuthenticationFailed),
                _ => PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable),
            };
        }
        catch (UpCloudApiException)
        {
            // Every transport fault, deadline and unusable answer is an UpCloudApiException: it is the answer asked for.
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }
}
