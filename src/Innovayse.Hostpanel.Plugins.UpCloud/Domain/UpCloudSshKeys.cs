namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The SSH public keys the plugin passes on in the <c>login_user</c> of a create: one line of printable ASCII, at most
/// <see cref="MaxLength"/> characters, that starts with a key type the OpenSSH format names.
/// </summary>
public static class UpCloudSshKeys
{
    /// <summary>
    /// The longest key the plugin accepts, in characters.
    /// </summary>
    public const int MaxLength = 8192;

    /// <summary>
    /// The starts of the key types the plugin accepts.
    /// </summary>
    private static readonly string[] KeyTypes = ["ssh-rsa ", "ssh-ed25519 ", "ecdsa-sha2-", "sk-ssh-ed25519@", "sk-ecdsa-"];

    /// <summary>
    /// Tells whether a key can be sent.
    /// </summary>
    /// <param name="key">The public key.</param>
    /// <returns><see langword="true"/> for one well formed line.</returns>
    public static bool IsValid(string key)
    {
        if (key.Length == 0 || key.Length > MaxLength || key.Any(character => character < ' ' || character > '~'))
        {
            return false;
        }

        return KeyTypes.Any(type => key.StartsWith(type, StringComparison.Ordinal));
    }
}
