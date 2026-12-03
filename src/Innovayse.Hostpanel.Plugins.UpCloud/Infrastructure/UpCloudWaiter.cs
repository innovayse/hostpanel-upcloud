using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure;

/// <summary>
/// Waits for a server to reach a state. It reads the server, then every <see cref="UpCloudPolling.IntervalSeconds"/>
/// seconds again, until the state is reached or the given time has passed on the clock. A server that has not
/// reached the state by then is reported to the caller as such, because the platform accepted the call and is still at
/// work; a server that cannot be read is thrown, because what the change left behind is not known and the host
/// retries the operation, which is safe because every operation is idempotent.
/// </summary>
internal sealed class UpCloudWaiter
{
    /// <summary>
    /// Reads one server.
    /// </summary>
    private readonly Func<Guid, CancellationToken, Task<UpCloudResult<UpCloudServer>>> _read;

    /// <summary>
    /// The clock the pauses between two reads and the time of the whole wait are measured on, so a test does not wait.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Initializes the waiter.
    /// </summary>
    /// <param name="read">Reads one server by its id.</param>
    /// <param name="time">The clock the pauses and the time of the wait are measured on.</param>
    public UpCloudWaiter(Func<Guid, CancellationToken, Task<UpCloudResult<UpCloudServer>>> read, TimeProvider time)
    {
        _read = read;
        _time = time;
    }

    /// <summary>
    /// Waits until a server is in the wanted state.
    /// </summary>
    /// <param name="id">The platform's id of the server.</param>
    /// <param name="operation">The label of the call that started the change, for the exception.</param>
    /// <param name="reached">Tells whether a server is in the wanted state.</param>
    /// <param name="patience">The longest the wait lasts on the clock.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server as it was when it reached the state, or the wait that ran out.</returns>
    /// <exception cref="UpCloudApiException">The server could not be read.</exception>
    public Task<UpCloudWait> WaitForAsync(
        Guid id,
        string operation,
        Func<UpCloudServer, bool> reached,
        TimeSpan patience,
        CancellationToken ct)
    {
        return WaitForAsync(id, operation, _ => true, reached, patience, ct);
    }

    /// <summary>
    /// Waits until a server is in the wanted state, but accepts that state only after the change has been seen to
    /// begin. A platform can show the state from before a change for a moment after it accepted the call, and that
    /// state can already be the wanted one (a restarted server is started before and after), so the wait is not over
    /// until the server has shown it is changing.
    /// </summary>
    /// <param name="id">The platform's id of the server.</param>
    /// <param name="operation">The label of the call that started the change, for the exception.</param>
    /// <param name="began">Tells whether a server shows the change has begun.</param>
    /// <param name="reached">Tells whether a server is in the wanted state.</param>
    /// <param name="patience">The longest the wait lasts on the clock.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The server as it was when it reached the state after the change began, or the wait that ran out.
    /// </returns>
    /// <exception cref="UpCloudApiException">The server could not be read.</exception>
    public async Task<UpCloudWait> WaitForAsync(
        Guid id,
        string operation,
        Func<UpCloudServer, bool> began,
        Func<UpCloudServer, bool> reached,
        TimeSpan patience,
        CancellationToken ct)
    {
        var start = _time.GetTimestamp();
        var changing = false;
        while (true)
        {
            var read = await _read(id, ct);
            if (read.Failure is not null)
            {
                throw new UpCloudApiException(
                    UpCloudApiFailureKind.Unexpected,
                    operation,
                    "the server could not be read while waiting");
            }

            changing = changing || began(read.Value);
            if (changing && reached(read.Value))
            {
                return UpCloudWait.Reached(read.Value);
            }

            if (_time.GetElapsedTime(start) >= patience)
            {
                return UpCloudWait.RanOut(changing);
            }

            await Task.Delay(UpCloudPolling.Interval, _time, ct);
        }
    }
}
