using Innovayse.Hostpanel.Plugins.UpCloud.Domain;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to one UpCloud account. Every method returns the value, or a clear, final refusal as an
/// <see cref="UpCloudResult"/>; an answer that leaves the outcome unknown (a rate limit, a server error, a state
/// conflict, any other error, an answer that is too large or too slow, an unreachable platform) is thrown as a
/// <see cref="Domain.Exceptions.UpCloudApiException"/>. A method that starts a power or plan change returns after the
/// change has shown, or after the bounded wait with <see cref="Domain.Enums.UpCloudFailure.Unfinished"/>.
/// </summary>
public interface IUpCloudApi
{
    /// <summary>
    /// Reads a server with its addresses and disks.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or <c>NotFound</c> when the account holds none under the id.</returns>
    Task<UpCloudResult<UpCloudServer>> GetServerAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Finds the servers that carry the service label of a service.
    /// </summary>
    /// <param name="serviceId">The host's id of the service.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every server that carries the label exactly; empty when there is none.</returns>
    Task<UpCloudResult<IReadOnlyList<UpCloudServer>>> FindServersOfServiceAsync(int serviceId, CancellationToken ct);

    /// <summary>
    /// Reads one page of the servers of the account.
    /// </summary>
    /// <param name="offset">The offset of the page, a multiple of <see cref="UpCloudPaging.PageSize"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page.</returns>
    Task<UpCloudResult<UpCloudPage<UpCloudServer>>> ListServersAsync(int offset, CancellationToken ct);

    /// <summary>
    /// Lists the plans, every plan once.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The plans.</returns>
    Task<UpCloudResult<IReadOnlyList<UpCloudPlan>>> ListPlansAsync(CancellationToken ct);

    /// <summary>
    /// Lists the template storages a server can be created from, every template once.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The templates that are online.</returns>
    Task<UpCloudResult<IReadOnlyList<UpCloudTemplate>>> ListTemplatesAsync(CancellationToken ct);

    /// <summary>
    /// Lists the ids of the zones the account may create servers in.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The zone ids.</returns>
    Task<UpCloudResult<IReadOnlyList<string>>> ListZonesAsync(CancellationToken ct);

    /// <summary>
    /// Reads the account the credentials belong to, to prove they are accepted.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or the refusal.</returns>
    Task<UpCloudResult> CheckAccountAsync(CancellationToken ct);

    /// <summary>
    /// Creates a server from a template. It does not wait: the answer of the call carries the only copy of the root
    /// password, so it is returned as soon as the platform has accepted the create.
    /// </summary>
    /// <param name="server">What to create.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The new server and the password the platform generated, or the refusal.</returns>
    Task<UpCloudResult<UpCloudCreatedServer>> CreateServerAsync(UpCloudNewServer server, CancellationToken ct);

    /// <summary>
    /// Starts a stopped server and waits until it shows <c>started</c>.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <c>Unfinished</c>, or the refusal.</returns>
    Task<UpCloudResult> StartAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Stops a started server and waits until it shows <c>stopped</c>.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="hard">
    /// <see langword="true"/> to cut the power at once, <see langword="false"/> to ask the operating system to shut
    /// down within the soft stop timeout.
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <c>Unfinished</c>, or the refusal.</returns>
    Task<UpCloudResult> StopAsync(Guid id, bool hard, CancellationToken ct);

    /// <summary>
    /// Restarts a started server. The platform shows no state that changes, so there is nothing to wait for.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or the refusal.</returns>
    Task<UpCloudResult> RestartAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Moves a server to another plan and waits until it shows the plan and is settled.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="plan">The plan name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <c>Unfinished</c>, or the refusal.</returns>
    Task<UpCloudResult> ChangePlanAsync(Guid id, string plan, CancellationToken ct);

    /// <summary>
    /// Turns the VNC remote access of a server on with a password the client chose, then reads the server to learn the
    /// host and port. No stop is needed: only a change of the access kind needs a stopped server.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="password">The VNC password, 8 characters of a-z, A-Z and 0-9. Secret.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The access the platform now shows, or the refusal; <c>NotFound</c> when the account holds no such server.</returns>
    Task<UpCloudResult<UpCloudRemoteAccess>> EnableRemoteAccessAsync(Guid id, string password, CancellationToken ct);

    /// <summary>
    /// Rebuilds a stopped server with <c>POST /1.3/server/{uuid}/rebuild</c>: the disk is detached and deleted, a clone
    /// of the template takes its place, and the root user gets the SSH key and no password. It does not wait: the
    /// platform answers <c>202</c> with the server in <c>maintenance</c> and returns it to <c>stopped</c> when done.
    /// </summary>
    /// <param name="rebuild">What to rebuild.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success once the platform accepted the rebuild, or the refusal; <c>NotFound</c> when the account holds no such server.</returns>
    Task<UpCloudResult> RebuildServerAsync(UpCloudRebuild rebuild, CancellationToken ct);

    /// <summary>
    /// Deletes a stopped server together with its storages and their backups, which UpCloud would otherwise go on
    /// billing.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or the refusal; <c>NotFound</c> when the account holds no such server.</returns>
    Task<UpCloudResult> DeleteServerAsync(Guid id, CancellationToken ct);
}
