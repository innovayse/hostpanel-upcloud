using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The change of a server: its plan, or its remote access. A member left <see langword="null"/> is not sent.
/// </summary>
/// <param name="Plan">The plan name.</param>
/// <param name="RemoteAccessEnabled"><c>yes</c> to turn the remote access on.</param>
/// <param name="RemoteAccessPassword">The VNC password, 8 characters of a-z, A-Z and 0-9. Secret.</param>
internal sealed record UpCloudModifyServerWire(
    [property: JsonPropertyName("plan"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Plan = null,
    [property: JsonPropertyName("remote_access_enabled"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RemoteAccessEnabled = null,
    [property: JsonPropertyName("remote_access_password"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RemoteAccessPassword = null)
{
    /// <summary>
    /// Describes the change without the password, so a log line or a failed assertion cannot leak it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"UpCloudModifyServerWire {{ Plan = {Plan}, RemoteAccessEnabled = {RemoteAccessEnabled}, RemoteAccessPassword = *** }}";
    }
}
