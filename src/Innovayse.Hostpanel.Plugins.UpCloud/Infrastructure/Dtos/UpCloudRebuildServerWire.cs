using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// A rebuild as UpCloud API 1.3 documents it.
/// </summary>
/// <param name="CloneSource">The UUID of the public template to clone.</param>
/// <param name="DetachDisk">The UUID of the storage to detach and replace.</param>
/// <param name="DeleteDetachedDisk"><c>yes</c> to delete the detached storage.</param>
/// <param name="PasswordDelivery"><c>none</c>, <c>email</c> or <c>sms</c>.</param>
/// <param name="LoginUser">The login user and its SSH keys.</param>
internal sealed record UpCloudRebuildServerWire(
    [property: JsonPropertyName("clone_source")] string CloneSource,
    [property: JsonPropertyName("detach_disk")] string DetachDisk,
    [property: JsonPropertyName("delete_detached_disk")] string DeleteDetachedDisk,
    [property: JsonPropertyName("password_delivery")] string PasswordDelivery,
    [property: JsonPropertyName("login_user")] UpCloudLoginUserWire LoginUser);
