using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure;

/// <summary>
/// How a wait for a server to reach a state ended: it reached the state, or the time ran out first. What a run out
/// wait means is the caller's to decide: a power change and a plan change answer that the platform is still
/// at work, and the caller may also turn it into an exception.
/// </summary>
internal sealed class UpCloudWait
{
    /// <summary>
    /// The server as it was when it reached the state, or <see langword="null"/> when the time ran out.
    /// </summary>
    private readonly UpCloudServer? _server;

    /// <summary>
    /// Whether the server was seen changing before the time ran out.
    /// </summary>
    private readonly bool _changeSeen;

    /// <summary>
    /// Initializes the wait.
    /// </summary>
    /// <param name="server">The server that reached the state, or <see langword="null"/>.</param>
    /// <param name="changeSeen">Whether the server was seen changing.</param>
    private UpCloudWait(UpCloudServer? server, bool changeSeen)
    {
        _server = server;
        _changeSeen = changeSeen;
    }

    /// <summary>
    /// Gets a value indicating whether the server reached the state.
    /// </summary>
    public bool IsReached => _server is not null;

    /// <summary>
    /// Builds the end of a wait that reached the state.
    /// </summary>
    /// <param name="server">The server as it was when it reached the state.</param>
    /// <returns>The wait.</returns>
    public static UpCloudWait Reached(UpCloudServer server)
    {
        return new UpCloudWait(server, true);
    }

    /// <summary>
    /// Builds the end of a wait whose time ran out.
    /// </summary>
    /// <param name="changeSeen">Whether the server was seen changing before the time ran out.</param>
    /// <returns>The wait.</returns>
    public static UpCloudWait RanOut(bool changeSeen)
    {
        return new UpCloudWait(null, changeSeen);
    }

    /// <summary>
    /// Takes the server that reached the state, for a caller that cannot answer that the platform is still at work.
    /// </summary>
    /// <param name="operation">The label of the call that started the change, for the exception.</param>
    /// <returns>The server as it was when it reached the state.</returns>
    /// <exception cref="UpCloudApiException">The time ran out before the server reached the state.</exception>
    public UpCloudServer Require(string operation)
    {
        return _server ?? throw new UpCloudApiException(
            UpCloudApiFailureKind.Unsettled,
            operation,
            _changeSeen
                ? "the server did not reach the wanted state in time"
                : "the server did not show the change in time");
    }
}
