namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

/// <summary>
/// The facts the plugin keeps about a server in the host's plugin store, because UpCloud has no field for them. The
/// values are fixed.
/// </summary>
public enum UpCloudMark
{
    /// <summary>
    /// The host suspended the server: it is stopped and a client may neither start nor change it.
    /// </summary>
    Suspended = 1,

    /// <summary>
    /// The plugin is about to send, or has sent, a rebuild of the server. The value of the mark is the UUID of the disk
    /// the rebuild replaces, so a repeated rebuild can tell from that disk whether the platform already wiped it.
    /// </summary>
    Rebuilding = 2,
}
