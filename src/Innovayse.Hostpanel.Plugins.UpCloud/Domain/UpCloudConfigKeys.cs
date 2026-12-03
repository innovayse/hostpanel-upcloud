namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The keys of the settings the plugin reads, as written in the <c>settings</c> of <c>plugin.json</c>, and of the product
/// options a product may carry.
/// </summary>
public static class UpCloudConfigKeys
{
    /// <summary>
    /// The plugin setting that names the zone new servers are created in when the product names none.
    /// </summary>
    public const string Zone = "zone";

    /// <summary>
    /// The product option that names the zone of the servers of one product, in place of the setting.
    /// </summary>
    public const string ZoneOption = "zone";
}
