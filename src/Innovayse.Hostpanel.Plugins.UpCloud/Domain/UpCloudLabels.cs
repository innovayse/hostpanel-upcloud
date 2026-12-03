using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The label that ties a server to the host's service: key <see cref="ServiceKey"/>, value the service id in decimal. It
/// is written once, when the server is created, and a create looks it up first, so a retry after a lost answer finds
/// the server an earlier attempt created instead of paying for a second one.
/// </summary>
public static class UpCloudLabels
{
    /// <summary>
    /// The key of the service label.
    /// </summary>
    public const string ServiceKey = "hostpanel_service";

    /// <summary>
    /// The separator the <c>label</c> filter of <c>GET /1.3/server</c> puts between a key and a value.
    /// </summary>
    private const string FilterSeparator = "=";

    /// <summary>
    /// Builds the service label of a service.
    /// </summary>
    /// <param name="serviceId">The host's id of the service.</param>
    /// <returns>The label.</returns>
    public static UpCloudLabel ForService(int serviceId)
    {
        return new UpCloudLabel(ServiceKey, serviceId.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Builds the value of the <c>label</c> query argument that finds the servers of a service.
    /// </summary>
    /// <param name="serviceId">The host's id of the service.</param>
    /// <returns>The filter, <c>hostpanel_service=&lt;id&gt;</c>, in clear text.</returns>
    public static string FilterFor(int serviceId)
    {
        var label = ForService(serviceId);
        return label.Key + FilterSeparator + label.Value;
    }

    /// <summary>
    /// Tells whether a server carries the service label of a service. The filter of the listing is not trusted alone:
    /// the plugin checks the label itself.
    /// </summary>
    /// <param name="labels">The labels of the server.</param>
    /// <param name="serviceId">The host's id of the service.</param>
    /// <returns><see langword="true"/> when one label has the key and the value exactly.</returns>
    public static bool IsOwnedBy(IReadOnlyList<UpCloudLabel> labels, int serviceId)
    {
        var wanted = ForService(serviceId);
        return labels.Any(label => label == wanted);
    }
}
