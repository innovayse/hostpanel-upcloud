using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// One label.
/// </summary>
/// <param name="Key">The key.</param>
/// <param name="Value">The value.</param>
internal sealed record UpCloudLabelWire(
    [property: JsonPropertyName("key")] string? Key,
    [property: JsonPropertyName("value")] string? Value);
