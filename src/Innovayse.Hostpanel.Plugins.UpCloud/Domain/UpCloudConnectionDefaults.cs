namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// Where the UpCloud API answers. The documentation gives one base address, <c>https://api.upcloud.com/</c>, and the
/// plugin sends the credentials nowhere else.
/// </summary>
public static class UpCloudConnectionDefaults
{
    /// <summary>
    /// The host name of the UpCloud API, the only host the plugin talks to.
    /// </summary>
    public const string Host = "api.upcloud.com";

    /// <summary>
    /// The port the API answers on, the standard HTTPS port.
    /// </summary>
    public const int Port = 443;
}
