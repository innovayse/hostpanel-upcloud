using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The labels of a server, read and written.
/// </summary>
/// <param name="Label">The labels.</param>
internal sealed record UpCloudLabelsWire(
    [property: JsonPropertyName("label")] IReadOnlyList<UpCloudLabelWire>? Label);
