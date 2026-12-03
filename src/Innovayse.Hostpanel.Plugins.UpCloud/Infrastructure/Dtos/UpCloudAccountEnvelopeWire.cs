using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The body of <c>GET /1.3/account</c>; only its presence is read.
/// </summary>
/// <param name="Account">The account.</param>
internal sealed record UpCloudAccountEnvelopeWire(
    [property: JsonPropertyName("account")] UpCloudAccountWire? Account);
