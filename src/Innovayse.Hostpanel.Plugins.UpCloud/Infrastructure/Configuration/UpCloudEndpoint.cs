using System.Net.Http.Headers;
using System.Text;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;

/// <summary>
/// Where the UpCloud API answers and the credentials the plugin signs its requests with. The API has one address,
/// <see cref="UpCloudConnectionDefaults.Host"/> over HTTPS on port <see cref="UpCloudConnectionDefaults.Port"/>, and the
/// plugin sends credentials nowhere else: a server record that names another host or port, or is saved without SSL,
/// gets no endpoint. Two kinds of credentials are read from the record, both stored encrypted by the host: an API token
/// (<see cref="PanelServerConnection.ApiToken"/>), sent as a bearer token, which UpCloud recommends; or an API sub
/// account user name and password (<see cref="PanelServerConnection.Username"/> and
/// <see cref="PanelServerConnection.Password"/>), sent with HTTP Basic, which UpCloud documents as discouraged and to be
/// disabled later. A token wins when both are saved. The credentials go only in the authorization header and never
/// appear in <see cref="ToString"/>.
/// </summary>
public sealed class UpCloudEndpoint
{
    /// <summary>
    /// The scheme of a token.
    /// </summary>
    private const string BearerScheme = "Bearer";

    /// <summary>
    /// The scheme of a user name and a password.
    /// </summary>
    private const string BasicScheme = "Basic";

    /// <summary>
    /// The separator between the user name and the password of HTTP Basic, which therefore may not be in a user name.
    /// </summary>
    private const char BasicSeparator = ':';

    /// <summary>
    /// The separator between two query arguments.
    /// </summary>
    private const string ArgumentSeparator = "&";

    /// <summary>
    /// The separator between the name and the value of a query argument.
    /// </summary>
    private const string ValueSeparator = "=";

    /// <summary>
    /// The address of the API: the one host, HTTPS, the standard port.
    /// </summary>
    private static readonly Uri ApiAddress =
        new UriBuilder(Uri.UriSchemeHttps, UpCloudConnectionDefaults.Host, UpCloudConnectionDefaults.Port).Uri;

    /// <summary>
    /// The scheme of the authorization header, <see cref="BearerScheme"/> or <see cref="BasicScheme"/>.
    /// </summary>
    private readonly string _scheme;

    /// <summary>
    /// The value of the authorization header; a secret, kept private so only the header builder reads it.
    /// </summary>
    private readonly string _parameter;

    /// <summary>
    /// Initializes the endpoint.
    /// </summary>
    /// <param name="scheme">The scheme of the authorization header.</param>
    /// <param name="parameter">The value of the authorization header.</param>
    private UpCloudEndpoint(string scheme, string parameter)
    {
        _scheme = scheme;
        _parameter = parameter;
    }

    /// <summary>
    /// Gets the address of the API, ending at its root.
    /// </summary>
    public Uri BaseAddress => ApiAddress;

    /// <summary>
    /// Gets a value indicating whether the endpoint signs with a token rather than a user name and a password.
    /// </summary>
    public bool UsesToken => _scheme == BearerScheme;

    /// <summary>
    /// Builds the endpoint of a server the host saved.
    /// </summary>
    /// <param name="server">The server: host name, optional port, the SSL setting and the credentials.</param>
    /// <returns>
    /// The endpoint, or <see langword="null"/> when the server is not saved with SSL, the host name or port is not the
    /// API's, or neither a usable token nor a usable user name and password is saved.
    /// </returns>
    public static UpCloudEndpoint? TryCreate(PanelServerConnection server)
    {
        if (!server.UseSsl || !IsApiServer(server))
        {
            return null;
        }

        if (IsUsable(server.ApiToken))
        {
            return new UpCloudEndpoint(BearerScheme, server.ApiToken);
        }

        // The pair is base64 encoded, so a space in the password is harmless; a control character is still refused.
        var passwordUsable = !string.IsNullOrEmpty(server.Password) && !server.Password.Any(char.IsControl);
        if (IsUsable(server.Username) && passwordUsable && !server.Username.Contains(BasicSeparator))
        {
            var pair = server.Username + BasicSeparator + server.Password;
            return new UpCloudEndpoint(BasicScheme, Convert.ToBase64String(Encoding.UTF8.GetBytes(pair)));
        }

        return null;
    }

    /// <summary>
    /// Builds the address of a call.
    /// </summary>
    /// <param name="path">The path below the root, such as <c>1.3/server</c>.</param>
    /// <param name="query">The query arguments, holding every name and value in clear text.</param>
    /// <returns>The absolute address with the arguments escaped.</returns>
    public Uri Resolve(string path, IEnumerable<KeyValuePair<string, string>> query)
    {
        var text = string.Join(
            ArgumentSeparator,
            query.Select(pair => Uri.EscapeDataString(pair.Key) + ValueSeparator + Uri.EscapeDataString(pair.Value)));
        return new UriBuilder(BaseAddress) { Path = "/" + path, Query = text }.Uri;
    }

    /// <summary>
    /// Builds the authorization header of a request.
    /// </summary>
    /// <returns>The header; its value is a secret.</returns>
    public AuthenticationHeaderValue Authorization()
    {
        return new AuthenticationHeaderValue(_scheme, _parameter);
    }

    /// <summary>
    /// Describes the endpoint without its credentials, so a log line or a failed assertion cannot leak them.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"UpCloudEndpoint {{ BaseAddress = {BaseAddress}, Scheme = {_scheme}, Credentials = *** }}";
    }

    /// <summary>
    /// Tells whether a saved server names the API: its host name, and no port or the standard one.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns><see langword="true"/> when requests to the server would reach the API and nothing else.</returns>
    private static bool IsApiServer(PanelServerConnection server)
    {
        var isApiHost = string.Equals(server.Hostname, UpCloudConnectionDefaults.Host, StringComparison.OrdinalIgnoreCase);
        return isApiHost && (server.Port is null || server.Port == UpCloudConnectionDefaults.Port);
    }

    /// <summary>
    /// Tells whether a credential can be sent in a header: present, and without a space or a control character.
    /// </summary>
    /// <param name="value">The credential, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for a usable value.</returns>
    private static bool IsUsable([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? value)
    {
        return !string.IsNullOrEmpty(value) && !value.Any(character => char.IsWhiteSpace(character) || char.IsControl(character));
    }
}
