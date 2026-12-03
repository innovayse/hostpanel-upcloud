using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The list of <c>GET /1.3/plan</c>.
/// </summary>
/// <param name="Plan">The plans.</param>
internal sealed record UpCloudPlanListWire(
    [property: JsonPropertyName("plan")] IReadOnlyList<UpCloudPlanWire>? Plan);
