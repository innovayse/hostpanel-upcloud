using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// A disk cloned from a template.
/// </summary>
/// <param name="Action"><c>clone</c>.</param>
/// <param name="Storage">The UUID of the template.</param>
/// <param name="Title">The title of the new disk.</param>
/// <param name="Size">The size in GiB, the plan's.</param>
/// <param name="Tier">The storage tier, the plan's.</param>
internal sealed record UpCloudCreateStorageDeviceWire(
    [property: JsonPropertyName("action")] string Action,
    [property: JsonPropertyName("storage")] string Storage,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("size")] long Size,
    [property: JsonPropertyName("tier")] string Tier);
