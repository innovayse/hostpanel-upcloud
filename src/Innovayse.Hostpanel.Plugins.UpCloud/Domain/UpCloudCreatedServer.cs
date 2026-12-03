namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The answer of a create: the server as the platform first describes it, and the one time password it generated.
/// </summary>
/// <param name="Server">The new server, usually still in <c>maintenance</c>.</param>
/// <param name="Password">
/// The root password the platform generated and returned once, or <see langword="null"/> when the answer carries none.
/// Secret: it is never logged and never printed.
/// </param>
public sealed record UpCloudCreatedServer(UpCloudServer Server, string? Password)
{
    /// <summary>
    /// Describes the answer without the password, so a log line or a failed assertion cannot leak it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"UpCloudCreatedServer {{ Server = {Server.Reference}, Password = *** }}";
    }
}
