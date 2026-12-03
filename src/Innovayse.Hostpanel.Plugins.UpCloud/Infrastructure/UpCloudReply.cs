using System.Net;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure;

/// <summary>
/// The successful answer to a call, read completely within the limits.
/// </summary>
/// <param name="Status">The HTTP status, always a success.</param>
/// <param name="Text">The body; empty for an answer without one.</param>
internal sealed record UpCloudReply(HttpStatusCode Status, string Text)
{
    /// <summary>
    /// Describes the answer without its body, which may carry the root password of a create or the VNC password of a
    /// server, so a log line or a failed assertion cannot leak it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"UpCloudReply {{ Status = {(int)Status}, Text = *** }}";
    }
}
