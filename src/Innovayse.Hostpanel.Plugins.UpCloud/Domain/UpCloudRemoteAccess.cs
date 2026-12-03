namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The remote access (VNC console) of a server as the platform reports it: whether it is on, the kind, and where and
/// with which password a VNC client connects.
/// </summary>
/// <param name="Enabled">Whether the platform shows <c>remote_access_enabled</c> as <c>yes</c>.</param>
/// <param name="IsVnc">Whether the kind is VNC, the only kind API 1.3 documents; an answer without a kind counts as VNC.</param>
/// <param name="Host">The host name to connect to, or empty when the answer has none.</param>
/// <param name="Port">The TCP port to connect to, or 0 when the answer has none or a malformed one.</param>
/// <param name="Password">The password the platform reports, or <see langword="null"/> when the answer has none. Secret.</param>
public sealed record UpCloudRemoteAccess(bool Enabled, bool IsVnc, string Host, int Port, string? Password)
{
    /// <summary>
    /// Gets a value indicating whether a VNC client can connect with what the platform reported: access is on, of the
    /// VNC kind, and the host, the port and the password are all present.
    /// </summary>
    public bool IsReady =>
        Enabled
        && IsVnc
        && !string.IsNullOrWhiteSpace(Host)
        && Port is >= 1 and <= 65535
        && !string.IsNullOrEmpty(Password);

    /// <summary>
    /// Describes the access without the password, so a log line or a failed assertion cannot leak it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"UpCloudRemoteAccess {{ Enabled = {Enabled}, IsVnc = {IsVnc}, Host = {Host}, Port = {Port}, Password = *** }}";
    }
}
