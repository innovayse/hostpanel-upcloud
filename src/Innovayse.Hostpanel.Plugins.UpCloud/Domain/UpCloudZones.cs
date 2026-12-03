namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The zone ids the plugin accepts before it asks the platform, such as <c>de-fra1</c> or <c>fi-hel1</c>: 2 to
/// <see cref="MaxLength"/> lower case letters, digits and inner hyphens. Whether the zone exists is checked against
/// <c>GET /1.3/zone</c> before a create.
/// </summary>
public static class UpCloudZones
{
    /// <summary>
    /// The longest zone id the plugin accepts, in characters.
    /// </summary>
    public const int MaxLength = 64;

    /// <summary>
    /// Picks the zone of a create: the location the host chose, otherwise the product option when the product names
    /// one, otherwise the plugin setting.
    /// </summary>
    /// <param name="locationId">The location the host chose, or <see langword="null"/> or blank for none.</param>
    /// <param name="options">The product options, or <see langword="null"/> when the product has none.</param>
    /// <param name="setting">The zone of the plugin settings, or <see langword="null"/> when it is empty.</param>
    /// <returns>The zone without surrounding spaces, or <see langword="null"/> when neither names one.</returns>
    public static string? Choose(string? locationId, IReadOnlyDictionary<string, string>? options, string? setting)
    {
        if (!string.IsNullOrWhiteSpace(locationId))
        {
            return locationId.Trim();
        }

        if (options is not null
            && options.TryGetValue(UpCloudConfigKeys.ZoneOption, out var chosen)
            && !string.IsNullOrWhiteSpace(chosen))
        {
            return chosen.Trim();
        }

        return string.IsNullOrWhiteSpace(setting) ? null : setting.Trim();
    }

    /// <summary>
    /// Tells whether a zone id is well formed.
    /// </summary>
    /// <param name="zone">The zone id, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for 2 to 64 lower case letters, digits and inner hyphens.</returns>
    public static bool IsValid(string? zone)
    {
        if (zone is null || zone.Length < 2 || zone.Length > MaxLength || zone[0] == '-' || zone[^1] == '-')
        {
            return false;
        }

        return zone.All(character => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');
    }
}
