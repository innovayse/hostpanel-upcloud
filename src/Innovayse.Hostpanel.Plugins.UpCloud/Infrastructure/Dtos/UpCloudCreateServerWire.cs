using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The server to create from a template.
/// </summary>
/// <param name="Zone">The zone id.</param>
/// <param name="Title">The title.</param>
/// <param name="Hostname">The host name.</param>
/// <param name="Plan">The plan name.</param>
/// <param name="Labels">The service label.</param>
/// <param name="StorageDevices">The disk cloned from the template.</param>
/// <param name="LoginUser">The login user and its SSH key.</param>
/// <param name="PasswordDelivery"><c>none</c>: the password comes back in the answer and is sent nowhere else.</param>
/// <param name="Metadata"><c>yes</c> for a cloud-init template, which reads its key from the metadata service, otherwise <c>no</c>.</param>
internal sealed record UpCloudCreateServerWire(
    [property: JsonPropertyName("zone")] string Zone,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("hostname")] string Hostname,
    [property: JsonPropertyName("plan")] string Plan,
    [property: JsonPropertyName("labels")] UpCloudLabelsWire Labels,
    [property: JsonPropertyName("storage_devices")] UpCloudCreateStorageDevicesWire StorageDevices,
    [property: JsonPropertyName("login_user")] UpCloudLoginUserWire LoginUser,
    [property: JsonPropertyName("password_delivery")] string PasswordDelivery,
    [property: JsonPropertyName("metadata")] string Metadata);
