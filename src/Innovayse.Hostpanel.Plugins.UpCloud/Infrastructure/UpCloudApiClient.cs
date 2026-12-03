using System.Globalization;
using Innovayse.Hostpanel.Plugins.UpCloud.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure;

/// <summary>
/// The UpCloud API 1.3 for one account, on the client the host's transport provides. It sends the calls through
/// <see cref="UpCloudSender"/>, maps the answers to Domain types and waits for a power or plan change through
/// <see cref="UpCloudWaiter"/>.
/// </summary>
internal sealed class UpCloudApiClient : IUpCloudApi
{
    /// <summary>
    /// Sends the calls and reads the answers within the limits.
    /// </summary>
    private readonly UpCloudSender _sender;

    /// <summary>
    /// Waits for a server to show a change.
    /// </summary>
    private readonly UpCloudWaiter _waiter;

    /// <summary>
    /// Initializes the client.
    /// </summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the API answers and the credentials to sign with.</param>
    /// <param name="time">The clock the deadlines and the waits are measured on.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    public UpCloudApiClient(
        HttpClient http,
        UpCloudEndpoint endpoint,
        TimeProvider time,
        ILogger logger,
        UpCloudLimits limits)
    {
        _sender = new UpCloudSender(http, endpoint, logger, limits, time);
        _waiter = new UpCloudWaiter(GetServerAsync, time);
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<UpCloudServer>> GetServerAsync(Guid id, CancellationToken ct)
    {
        var read = await _sender.SendAsync<UpCloudServerEnvelopeWire>(
            UpCloudCall.Get(UpCloudOperations.GetServer, UpCloudPaths.Server(id), []),
            ct);
        return read.Failure is { } failure
            ? UpCloudResult<UpCloudServer>.Fail(failure)
            : UpCloudResult<UpCloudServer>.Accept(
                UpCloudWireMapper.ToServer(read.Value.Server, UpCloudOperations.GetServer));
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<IReadOnlyList<UpCloudServer>>> FindServersOfServiceAsync(
        int serviceId,
        CancellationToken ct)
    {
        var listed = await _sender.SendAsync<UpCloudServersEnvelopeWire>(
            UpCloudCall.Get(
                UpCloudOperations.ListServers,
                UpCloudPaths.Servers,
                [new(UpCloudQuery.Label, UpCloudLabels.FilterFor(serviceId))]),
            ct);
        if (listed.Failure is { } failure)
        {
            return UpCloudResult<IReadOnlyList<UpCloudServer>>.Fail(failure);
        }

        // The filter of the platform is not trusted alone: only a server that carries the label exactly counts.
        IReadOnlyList<UpCloudServer> owned = (listed.Value.Servers?.Server ?? [])
            .Select(server => UpCloudWireMapper.ToServer(server, UpCloudOperations.ListServers))
            .Where(server => UpCloudLabels.IsOwnedBy(server.Labels, serviceId))
            .ToList();
        return UpCloudResult<IReadOnlyList<UpCloudServer>>.Accept(owned);
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<UpCloudPage<UpCloudServer>>> ListServersAsync(int offset, CancellationToken ct)
    {
        var listed = await _sender.SendAsync<UpCloudServersEnvelopeWire>(
            UpCloudCall.Get(
                UpCloudOperations.ListServers,
                UpCloudPaths.Servers,
                [
                    new(UpCloudQuery.Limit, UpCloudPaging.PageSize.ToString(CultureInfo.InvariantCulture)),
                    new(UpCloudQuery.Offset, offset.ToString(CultureInfo.InvariantCulture)),
                ]),
            ct);
        if (listed.Failure is { } failure)
        {
            return UpCloudResult<UpCloudPage<UpCloudServer>>.Fail(failure);
        }

        var servers = (listed.Value.Servers?.Server ?? [])
            .Select(server => UpCloudWireMapper.ToServer(server, UpCloudOperations.ListServers))
            .ToList();
        if (servers.Count > UpCloudPaging.PageSize)
        {
            throw new UpCloudApiException(
                UpCloudApiFailureKind.Unexpected,
                UpCloudOperations.ListServers,
                "the page holds more servers than were asked for");
        }

        return UpCloudResult<UpCloudPage<UpCloudServer>>.Accept(
            new UpCloudPage<UpCloudServer>(servers, UpCloudPaging.NextCursor(offset, servers.Count)));
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<IReadOnlyList<UpCloudPlan>>> ListPlansAsync(CancellationToken ct)
    {
        var listed = await _sender.SendAsync<UpCloudPlansEnvelopeWire>(
            UpCloudCall.Get(UpCloudOperations.ListPlans, UpCloudPaths.Plans, []),
            ct);
        return listed.Failure is { } failure
            ? UpCloudResult<IReadOnlyList<UpCloudPlan>>.Fail(failure)
            : UpCloudResult<IReadOnlyList<UpCloudPlan>>.Accept(UpCloudWireMapper.ToPlans(listed.Value));
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<IReadOnlyList<UpCloudTemplate>>> ListTemplatesAsync(CancellationToken ct)
    {
        var listed = await _sender.SendAsync<UpCloudStoragesEnvelopeWire>(
            UpCloudCall.Get(UpCloudOperations.ListTemplates, UpCloudPaths.Templates, []),
            ct);
        return listed.Failure is { } failure
            ? UpCloudResult<IReadOnlyList<UpCloudTemplate>>.Fail(failure)
            : UpCloudResult<IReadOnlyList<UpCloudTemplate>>.Accept(UpCloudWireMapper.ToTemplates(listed.Value));
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<IReadOnlyList<string>>> ListZonesAsync(CancellationToken ct)
    {
        var listed = await _sender.SendAsync<UpCloudZonesEnvelopeWire>(
            UpCloudCall.Get(UpCloudOperations.ListZones, UpCloudPaths.Zones, []),
            ct);
        return listed.Failure is { } failure
            ? UpCloudResult<IReadOnlyList<string>>.Fail(failure)
            : UpCloudResult<IReadOnlyList<string>>.Accept(UpCloudWireMapper.ToZones(listed.Value));
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult> CheckAccountAsync(CancellationToken ct)
    {
        var read = await _sender.SendAsync<UpCloudAccountEnvelopeWire>(
            UpCloudCall.Get(UpCloudOperations.GetAccount, UpCloudPaths.Account, []),
            ct);
        if (read.Failure is { } failure)
        {
            return UpCloudResult.Fail(failure);
        }

        return read.Value.Account is null
            ? throw new UpCloudApiException(
                UpCloudApiFailureKind.Unexpected,
                UpCloudOperations.GetAccount,
                "the answer holds no account")
            : UpCloudResult.Accept();
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<UpCloudCreatedServer>> CreateServerAsync(
        UpCloudNewServer server,
        CancellationToken ct)
    {
        var created = await _sender.SendAsync<UpCloudServerEnvelopeWire>(
            UpCloudCall.Post(UpCloudOperations.CreateServer, UpCloudPaths.Servers, UpCloudWireMapper.ToCreate(server)),
            ct);
        if (created.Failure is { } failure)
        {
            return UpCloudResult<UpCloudCreatedServer>.Fail(failure);
        }

        var wire = created.Value.Server;
        var password = wire?.Password is { Length: > 0 } text ? text : null;
        return UpCloudResult<UpCloudCreatedServer>.Accept(
            new UpCloudCreatedServer(UpCloudWireMapper.ToServer(wire, UpCloudOperations.CreateServer), password));
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult> StartAsync(Guid id, CancellationToken ct)
    {
        var started = await _sender.SendAsync(UpCloudCall.Post(UpCloudOperations.StartServer, UpCloudPaths.Start(id)), ct);
        if (started.Failure is { } failure)
        {
            return UpCloudResult.Fail(failure);
        }

        return await WaitForStateAsync(id, UpCloudOperations.StartServer, UpCloudServerState.Started, ct);
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult> StopAsync(Guid id, bool hard, CancellationToken ct)
    {
        var body = new UpCloudStopEnvelopeWire(
            new UpCloudStopWire(
                hard ? UpCloudQuery.HardStop : UpCloudQuery.SoftStop,
                UpCloudPolling.SoftStopSeconds.ToString(CultureInfo.InvariantCulture)));
        var stopped = await _sender.SendAsync(
            UpCloudCall.Post(UpCloudOperations.StopServer, UpCloudPaths.Stop(id), body),
            ct);
        if (stopped.Failure is { } failure)
        {
            return UpCloudResult.Fail(failure);
        }

        return await WaitForStateAsync(id, UpCloudOperations.StopServer, UpCloudServerState.Stopped, ct);
    }

    /// <inheritdoc/>
    public Task<UpCloudResult> RestartAsync(Guid id, CancellationToken ct)
    {
        var body = new UpCloudRestartEnvelopeWire(
            new UpCloudRestartWire(
                UpCloudQuery.SoftStop,
                UpCloudPolling.SoftStopSeconds.ToString(CultureInfo.InvariantCulture),
                UpCloudQuery.DestroyOnTimeout));
        return _sender.SendAsync(UpCloudCall.Post(UpCloudOperations.RestartServer, UpCloudPaths.Restart(id), body), ct);
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult> ChangePlanAsync(Guid id, string plan, CancellationToken ct)
    {
        var changed = await _sender.SendAsync(
            UpCloudCall.Put(
                UpCloudOperations.ChangePlan,
                UpCloudPaths.Server(id),
                new UpCloudModifyServerEnvelopeWire(new UpCloudModifyServerWire(plan))),
            ct);
        if (changed.Failure is { } failure)
        {
            return UpCloudResult.Fail(failure);
        }

        var wait = await _waiter.WaitForAsync(
            id,
            UpCloudOperations.ChangePlan,
            server => server.Plan == plan && server.IsSettled,
            UpCloudPolling.ChangeWait,
            ct);
        return wait.IsReached ? UpCloudResult.Accept() : UpCloudResult.Fail(UpCloudFailure.Unfinished);
    }

    /// <inheritdoc/>
    public async Task<UpCloudResult<UpCloudRemoteAccess>> EnableRemoteAccessAsync(
        Guid id,
        string password,
        CancellationToken ct)
    {
        var changed = await _sender.SendAsync(
            UpCloudCall.Put(
                UpCloudOperations.EnableRemoteAccess,
                UpCloudPaths.Server(id),
                new UpCloudModifyServerEnvelopeWire(
                    new UpCloudModifyServerWire(RemoteAccessEnabled: UpCloudQuery.YesWord, RemoteAccessPassword: password))),
            ct);
        if (changed.Failure is { } failure)
        {
            return UpCloudResult<UpCloudRemoteAccess>.Fail(failure);
        }

        var read = await GetServerAsync(id, ct);
        if (read.Failure is { } readFailure)
        {
            return UpCloudResult<UpCloudRemoteAccess>.Fail(readFailure);
        }

        return read.Value.RemoteAccess is { IsReady: true } access
            ? UpCloudResult<UpCloudRemoteAccess>.Accept(access)
            : throw new UpCloudApiException(
                UpCloudApiFailureKind.Unexpected,
                UpCloudOperations.EnableRemoteAccess,
                "the server shows no usable remote access after it was turned on");
    }

    /// <inheritdoc/>
    public Task<UpCloudResult> RebuildServerAsync(UpCloudRebuild rebuild, CancellationToken ct)
    {
        return _sender.SendAsync(
            UpCloudCall.Post(
                UpCloudOperations.RebuildServer,
                UpCloudPaths.Rebuild(rebuild.ServerId),
                UpCloudWireMapper.ToRebuild(rebuild)),
            ct);
    }

    /// <inheritdoc/>
    public Task<UpCloudResult> DeleteServerAsync(Guid id, CancellationToken ct)
    {
        return _sender.SendAsync(
            UpCloudCall.Delete(
                UpCloudOperations.DeleteServer,
                UpCloudPaths.Server(id),
                [new(UpCloudQuery.Storages, UpCloudQuery.Yes), new(UpCloudQuery.Backups, UpCloudQuery.DeleteBackups)]),
            ct);
    }

    /// <summary>
    /// Waits until a server shows a state.
    /// </summary>
    /// <param name="id">The UUID of the server.</param>
    /// <param name="operation">The label of the call that started the change.</param>
    /// <param name="state">The state wanted.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success when the state showed, <c>Unfinished</c> when the wait ran out first.</returns>
    /// <exception cref="UpCloudApiException">The server could not be read while waiting.</exception>
    private async Task<UpCloudResult> WaitForStateAsync(
        Guid id,
        string operation,
        UpCloudServerState state,
        CancellationToken ct)
    {
        var wait = await _waiter.WaitForAsync(id, operation, server => server.State == state, UpCloudPolling.ChangeWait, ct);
        return wait.IsReached ? UpCloudResult.Accept() : UpCloudResult.Fail(UpCloudFailure.Unfinished);
    }
}
