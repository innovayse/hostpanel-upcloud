using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Application.Interfaces;

/// <summary>
/// The marks the plugin keeps about a server, outside UpCloud: that the host suspended it, and which disk a rebuild in
/// flight replaces.
/// They live in the host's plugin store, which only this plugin writes, so nothing else
/// can replace them. A store that cannot be reached throws, so the host retries.
/// </summary>
public interface IUpCloudMarks
{
    /// <summary>
    /// Tells whether a mark is set on a server.
    /// </summary>
    /// <param name="id">The platform's id of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the mark is set.</returns>
    Task<bool> IsSetAsync(Guid id, UpCloudMark mark, CancellationToken ct);

    /// <summary>
    /// Sets or clears a mark. Setting a mark that is set, and clearing one that is not, change nothing.
    /// </summary>
    /// <param name="id">The platform's id of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="present"><see langword="true"/> to set the mark, <see langword="false"/> to clear it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the store holds the new state.</returns>
    Task SetAsync(Guid id, UpCloudMark mark, bool present, CancellationToken ct);

    /// <summary>
    /// Reads the value a mark holds.
    /// </summary>
    /// <param name="id">The platform's id of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The value, or <see langword="null"/> when the mark is not set.</returns>
    Task<string?> ReadAsync(Guid id, UpCloudMark mark, CancellationToken ct);

    /// <summary>
    /// Sets a mark with a value, replacing the value it held.
    /// </summary>
    /// <param name="id">The platform's id of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="value">The value; not empty, and nothing secret.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the store holds the value.</returns>
    Task WriteAsync(Guid id, UpCloudMark mark, string value, CancellationToken ct);

    /// <summary>
    /// Clears every mark of a server, for a server that has been deleted.
    /// </summary>
    /// <param name="id">The platform's id of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the store holds no mark of the server.</returns>
    Task ClearAsync(Guid id, CancellationToken ct);
}
