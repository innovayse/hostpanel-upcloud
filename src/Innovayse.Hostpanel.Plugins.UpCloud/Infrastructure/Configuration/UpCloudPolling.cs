namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;

/// <summary>
/// How long the plugin waits for a change of state. A wait reads the server, then again every
/// <see cref="IntervalSeconds"/> seconds, until the change shows or <see cref="ChangeSeconds"/> seconds have passed on
/// the clock the plugin was given, reads included, so a slow platform cannot stretch a wait. A create is not waited for:
/// its answer carries the only copy of the root password, so it is returned as soon as the platform accepted it.
/// </summary>
public static class UpCloudPolling
{
    /// <summary>
    /// The seconds between two reads of a server that is changing.
    /// </summary>
    public const int IntervalSeconds = 3;

    /// <summary>
    /// The seconds the wait for a power change or a plan change lasts at most.
    /// </summary>
    public const int ChangeSeconds = 90;

    /// <summary>
    /// The seconds the operating system is given to shut down on a soft stop or a restart before the platform cuts the
    /// power; UpCloud accepts 1 to 600. It is below <see cref="ChangeSeconds"/>, so a soft stop ends within the wait.
    /// </summary>
    public const int SoftStopSeconds = 60;

    /// <summary>
    /// Gets the pause between two reads of a server that is changing.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(IntervalSeconds);

    /// <summary>
    /// Gets the longest the wait for a power change or a plan change lasts.
    /// </summary>
    public static readonly TimeSpan ChangeWait = TimeSpan.FromSeconds(ChangeSeconds);
}
