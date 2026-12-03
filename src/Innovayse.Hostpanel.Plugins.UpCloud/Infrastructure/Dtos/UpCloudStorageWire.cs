using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// One storage of a listing.
/// </summary>
/// <param name="Uuid">The UUID.</param>
/// <param name="Title">The display name.</param>
/// <param name="Type"><c>template</c> for a template.</param>
/// <param name="State"><c>online</c> when it can be cloned.</param>
/// <param name="TemplateType"><c>cloud-init</c> for a cloud-init template.</param>
internal sealed record UpCloudStorageWire(
    [property: JsonPropertyName("uuid")] string? Uuid,
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("state")] string? State,
    [property: JsonPropertyName("template_type")] string? TemplateType);
