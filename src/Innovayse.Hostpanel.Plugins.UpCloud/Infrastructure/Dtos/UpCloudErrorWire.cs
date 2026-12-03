using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The error of an error answer. The message is deliberately not mapped: the plugin never reads it.
/// </summary>
/// <param name="ErrorCode">The machine readable code, such as <c>SERVER_NOT_FOUND</c>.</param>
internal sealed record UpCloudErrorWire(
    [property: JsonPropertyName("error_code")] string? ErrorCode);
