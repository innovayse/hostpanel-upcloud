using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of an error answer: <c>{"error": {...}}</c>.
/// </summary>
/// <param name="Error">The error, or <see langword="null"/> when the body has none.</param>
internal sealed record UpCloudErrorEnvelopeWire(
    [property: JsonPropertyName("error")] UpCloudErrorWire? Error);
