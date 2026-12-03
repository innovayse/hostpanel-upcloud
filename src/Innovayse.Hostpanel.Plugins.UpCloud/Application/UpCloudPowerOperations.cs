using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.UpCloud.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Application;

/// <summary>
/// Start, stop, reboot, suspend and unsuspend. Every operation reads the server first and acts only when its state is
/// not already the wanted one, so a repeat is a success. UpCloud has no suspension the host can set: a suspended server
/// is stopped (a soft stop) and carries the <see cref="UpCloudMark.Suspended"/> mark in the plugin store, and a start, a
/// reboot and a plan change are refused for it until the mark is cleared. The mark is set before the
/// stop, so a client cannot start a server between the two steps.
/// </summary>
internal sealed class UpCloudPowerOperations
{
    /// <summary>
    /// Structured logger; it receives only service ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The marks of the servers, which say whether one is suspended.
    /// </summary>
    private readonly IUpCloudMarks _marks;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="marks">The marks of the servers.</param>
    public UpCloudPowerOperations(ILogger logger, IUpCloudMarks marks)
    {
        _logger = logger;
        _marks = marks;
    }

    /// <summary>
    /// Powers a server on.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> for a running server, <c>AccessDenied</c> for a suspended one, otherwise the outcome of
    /// the start.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, or the server is changing state.
    /// </exception>
    public async Task<PanelActionResult> StartAsync(IUpCloudApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct))
        {
            return UpCloudServerAccess.Suspended();
        }

        if (server.State == UpCloudServerState.Started)
        {
            return PanelActionResult.AlreadyDone();
        }

        UpCloudServerAccess.RequireSettled(server);
        var started = await api.StartAsync(server.Id, ct);
        if (started.Failure is null)
        {
            _logger.LogInformation("UpCloud server of service {ServiceId} powered on.", service.ServiceId);
        }

        return UpCloudServerAccess.ActionFor(started, PanelActionResult.Done());
    }

    /// <summary>
    /// Asks a server to shut down: the operating system gets the soft stop timeout before the platform cuts the power.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a server that is off, otherwise the outcome of the stop.</returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, or the server is changing state.
    /// </exception>
    public Task<PanelActionResult> StopAsync(IUpCloudApi api, PanelService service, CancellationToken ct)
    {
        return StopServerAsync(api, service, false, ct);
    }

    /// <summary>
    /// Cuts the power of a server at once, without waiting for the operating system.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a server that is off, otherwise the outcome of the hard stop.</returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, or the server is changing state.
    /// </exception>
    public Task<PanelActionResult> PowerOffAsync(IUpCloudApi api, PanelService service, CancellationToken ct)
    {
        return StopServerAsync(api, service, true, ct);
    }

    /// <summary>
    /// Restarts a server.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AccessDenied</c> for a suspended server, <c>Other</c> for a server that is off (it is started, not
    /// restarted), otherwise the outcome of the reboot.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, or the server is changing state.
    /// </exception>
    public async Task<PanelActionResult> RebootAsync(IUpCloudApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct))
        {
            return UpCloudServerAccess.Suspended();
        }

        UpCloudServerAccess.RequireSettled(server);
        if (server.State == UpCloudServerState.Stopped)
        {
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        var rebooted = await api.RestartAsync(server.Id, ct);
        if (rebooted.Failure is null)
        {
            _logger.LogInformation("UpCloud server of service {ServiceId} rebooted.", service.ServiceId);
        }

        return UpCloudServerAccess.ActionFor(rebooted, PanelActionResult.Done());
    }

    /// <summary>
    /// Suspends a server: marks it, then stops it.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> for a server that is marked and off, otherwise <c>Succeeded</c> once both steps are in
    /// place.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown, or the server is changing state.
    /// </exception>
    public async Task<PanelActionResult> SuspendAsync(IUpCloudApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        UpCloudServerAccess.RequireSettled(server);
        var changed = false;
        if (!await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct))
        {
            await _marks.SetAsync(server.Id, UpCloudMark.Suspended, true, ct);
            changed = true;
        }

        if (server.State == UpCloudServerState.Started)
        {
            var stopped = await api.StopAsync(server.Id, false, ct);
            if (stopped.Failure is { } notStopped)
            {
                return UpCloudServerAccess.ActionFor(notStopped);
            }

            changed = true;
        }

        if (changed)
        {
            _logger.LogInformation("UpCloud server of service {ServiceId} suspended.", service.ServiceId);
        }

        return changed ? PanelActionResult.Done() : PanelActionResult.AlreadyDone();
    }

    /// <summary>
    /// Lifts a suspension by clearing the mark. The server stays off until the host starts it.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>AlreadyApplied</c> for a server that is not marked, otherwise <c>Succeeded</c> once the mark is cleared.
    /// </returns>
    /// <exception cref="UpCloudApiException">
    /// The platform answered something that leaves the outcome unknown.
    /// </exception>
    public async Task<PanelActionResult> UnsuspendAsync(IUpCloudApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (!await _marks.IsSetAsync(server.Id, UpCloudMark.Suspended, ct))
        {
            return PanelActionResult.AlreadyDone();
        }

        await _marks.SetAsync(server.Id, UpCloudMark.Suspended, false, ct);
        _logger.LogInformation("UpCloud server of service {ServiceId} unsuspended.", service.ServiceId);
        return PanelActionResult.Done();
    }

    /// <summary>
    /// Stops a server that is running, softly or hard.
    /// </summary>
    /// <param name="api">The client of the account.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="hard">Whether to cut the power at once.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a server that is off, otherwise the outcome of the stop.</returns>
    private async Task<PanelActionResult> StopServerAsync(
        IUpCloudApi api,
        PanelService service,
        bool hard,
        CancellationToken ct)
    {
        var loaded = await UpCloudServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return UpCloudServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (server.State == UpCloudServerState.Stopped)
        {
            return PanelActionResult.AlreadyDone();
        }

        UpCloudServerAccess.RequireSettled(server);
        var stopped = await api.StopAsync(server.Id, hard, ct);
        if (stopped.Failure is null)
        {
            _logger.LogInformation(
                hard ? "UpCloud server of service {ServiceId} powered off." : "UpCloud server of service {ServiceId} stopped.",
                service.ServiceId);
        }

        return UpCloudServerAccess.ActionFor(stopped, PanelActionResult.Done());
    }
}
