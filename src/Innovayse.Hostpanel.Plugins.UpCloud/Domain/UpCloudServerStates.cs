using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// Reads the <c>state</c> word of a server by its exact name, never with <see cref="Enum.TryParse{TEnum}(string?, out TEnum)"/>,
/// which also accepts numbers and comma lists.
/// </summary>
public static class UpCloudServerStates
{
    /// <summary>
    /// The word of a running server.
    /// </summary>
    public const string Started = "started";

    /// <summary>
    /// The word of a powered off server.
    /// </summary>
    public const string Stopped = "stopped";

    /// <summary>
    /// The word of a server the platform is working on.
    /// </summary>
    public const string Maintenance = "maintenance";

    /// <summary>
    /// The word of a server in error.
    /// </summary>
    public const string Error = "error";

    /// <summary>
    /// Reads a state word.
    /// </summary>
    /// <param name="word">The word, or <see langword="null"/> when the answer has none.</param>
    /// <returns>The state; <see cref="UpCloudServerState.Unknown"/> for anything else.</returns>
    public static UpCloudServerState Parse(string? word)
    {
        return word switch
        {
            Started => UpCloudServerState.Started,
            Stopped => UpCloudServerState.Stopped,
            Maintenance => UpCloudServerState.Maintenance,
            Error => UpCloudServerState.Error,
            _ => UpCloudServerState.Unknown,
        };
    }
}
