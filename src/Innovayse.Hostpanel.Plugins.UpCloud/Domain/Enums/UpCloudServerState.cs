namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

/// <summary>
/// The <c>state</c> of an UpCloud server. The values are fixed and never written anywhere.
/// </summary>
public enum UpCloudServerState
{
    /// <summary>
    /// A word the plugin does not know; treated as a server in the middle of a change.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// <c>started</c>: the server is running.
    /// </summary>
    Started = 1,

    /// <summary>
    /// <c>stopped</c>: the server is powered off.
    /// </summary>
    Stopped = 2,

    /// <summary>
    /// <c>maintenance</c>: the platform is working on the server, for example while it is created.
    /// </summary>
    Maintenance = 3,

    /// <summary>
    /// <c>error</c>: the platform reports the server in error.
    /// </summary>
    Error = 4,
}
