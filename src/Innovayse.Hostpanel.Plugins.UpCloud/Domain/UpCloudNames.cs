namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The server names the plugin accepts. The host's name is sent as the UpCloud <c>hostname</c> and <c>title</c>, so it
/// must be a host name: labels of lower case letters, digits and inner hyphens, 1 to 63 characters each, separated by
/// single dots, at most <see cref="MaxLength"/> characters in all. Anything else is refused before a call is sent.
/// </summary>
public static class UpCloudNames
{
    /// <summary>
    /// The longest name the plugin sends, in characters; the platform documents 1 to 128 for a host name.
    /// </summary>
    public const int MaxLength = 128;

    /// <summary>
    /// The longest label of a host name, in characters.
    /// </summary>
    private const int MaxLabelLength = 63;

    /// <summary>
    /// Tells whether a name can be sent as the host name and the title of a server.
    /// </summary>
    /// <param name="name">The name the host chose, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for a well formed lower case host name.</returns>
    public static bool IsValid(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > MaxLength)
        {
            return false;
        }

        return name.Split('.').All(IsValidLabel);
    }

    /// <summary>
    /// Tells whether one label of a host name is well formed.
    /// </summary>
    /// <param name="label">The label between two dots.</param>
    /// <returns><see langword="true"/> for 1 to 63 lower case letters, digits and inner hyphens.</returns>
    private static bool IsValidLabel(string label)
    {
        if (label.Length is 0 or > MaxLabelLength || label[0] == '-' || label[^1] == '-')
        {
            return false;
        }

        return label.All(character => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');
    }
}
