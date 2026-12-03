using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// Names the keys of the plugin store that hold the marks of a server. A key is 1 to 200 characters of letters, digits,
/// <c>.</c>, <c>-</c>, <c>_</c> and <c>:</c>, which these keys keep to.
/// </summary>
public static class UpCloudMarkKeys
{
    /// <summary>
    /// The start of every key; the store is the plugin's own, so no plugin id is needed.
    /// </summary>
    public const string Prefix = "server:";

    /// <summary>
    /// The value stored under a key whose mark is set. The mark is the key's presence, so the text only has to be non
    /// empty.
    /// </summary>
    public const string SetValue = "1";

    /// <summary>
    /// The word of the suspended mark in a key.
    /// </summary>
    private const string SuspendedWord = "suspended";

    /// <summary>
    /// The word of the rebuilding mark in a key.
    /// </summary>
    private const string RebuildingWord = "rebuilding";

    /// <summary>
    /// Builds the key that holds one mark of one server. The UUID of a server alone tells servers apart, whichever
    /// account they belong to.
    /// </summary>
    /// <param name="id">The platform's UUID of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>The key.</returns>
    /// <exception cref="InvalidOperationException">The mark is a value this code does not handle.</exception>
    public static string For(Guid id, UpCloudMark mark)
    {
        var word = mark switch
        {
            UpCloudMark.Suspended => SuspendedWord,
            UpCloudMark.Rebuilding => RebuildingWord,
            _ => throw new InvalidOperationException("The mark is a value this code does not handle."),
        };
        return Prefix + UpCloudReferences.Format(id) + ":" + word;
    }
}
