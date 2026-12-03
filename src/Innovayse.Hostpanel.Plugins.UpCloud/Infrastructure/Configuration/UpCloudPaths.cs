using Innovayse.Hostpanel.Plugins.UpCloud.Domain;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;

/// <summary>
/// The paths of the UpCloud API 1.3 calls the plugin makes, below the root of the API. A path that names a server is
/// built from a UUID, never from text a caller sent.
/// </summary>
internal static class UpCloudPaths
{
    /// <summary>
    /// The version segment of every path.
    /// </summary>
    public const string Version = "1.3";

    /// <summary>
    /// The servers of the account: list and create.
    /// </summary>
    public const string Servers = Version + "/server";

    /// <summary>
    /// The plans.
    /// </summary>
    public const string Plans = Version + "/plan";

    /// <summary>
    /// The zones.
    /// </summary>
    public const string Zones = Version + "/zone";

    /// <summary>
    /// The template storages.
    /// </summary>
    public const string Templates = Version + "/storage/template";

    /// <summary>
    /// The account the credentials belong to.
    /// </summary>
    public const string Account = Version + "/account";

    /// <summary>
    /// Builds the path of one server.
    /// </summary>
    /// <param name="id">The UUID of the server.</param>
    /// <returns>The path.</returns>
    public static string Server(Guid id)
    {
        return Servers + "/" + UpCloudReferences.Format(id);
    }

    /// <summary>
    /// Builds the path of the start of a server.
    /// </summary>
    /// <param name="id">The UUID of the server.</param>
    /// <returns>The path.</returns>
    public static string Start(Guid id)
    {
        return Server(id) + "/start";
    }

    /// <summary>
    /// Builds the path of the stop of a server.
    /// </summary>
    /// <param name="id">The UUID of the server.</param>
    /// <returns>The path.</returns>
    public static string Stop(Guid id)
    {
        return Server(id) + "/stop";
    }

    /// <summary>
    /// Builds the path of the restart of a server.
    /// </summary>
    /// <param name="id">The UUID of the server.</param>
    /// <returns>The path.</returns>
    public static string Restart(Guid id)
    {
        return Server(id) + "/restart";
    }

    /// <summary>
    /// Builds the path of the rebuild of a server.
    /// </summary>
    /// <param name="id">The UUID of the server.</param>
    /// <returns>The path.</returns>
    public static string Rebuild(Guid id)
    {
        return Server(id) + "/rebuild";
    }
}
