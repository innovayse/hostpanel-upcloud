using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>GET /1.3/plan</c>.
/// </summary>
/// <param name="Plans">The list.</param>
internal sealed record UpCloudPlansEnvelopeWire(
    [property: JsonPropertyName("plans")] UpCloudPlanListWire? Plans);
